using ParallelModel.Sdk.ML.Decomposition.Models.Requests;
using ParallelModel.Sdk.ML.Ensemble.Models.Requests;
using ParallelModel.Sdk.ML.FeatureExtraction.Models.Requests;
using ParallelModel.Sdk.ML.FeatureSelection.Models.Requests;
using ParallelModel.Sdk.ML.GaussianProcess.Models.Requests;
using ParallelModel.Sdk.ML.Impute.Models.Requests;
using ParallelModel.Sdk.ML.Isotonic.Models.Requests;
using ParallelModel.Sdk.ML.KernelRidge.Models.Requests;
using ParallelModel.Sdk.ML.LinearModel.Models.Requests;
using ParallelModel.Sdk.ML.ModelSelection.Models.Requests;
using ParallelModel.Sdk.ML.NaiveBayes.Models.Requests;
using ParallelModel.Sdk.ML.Neighbors.Models.Requests;
using ParallelModel.Sdk.ML.NeuralNetwork.Models.Requests;
using ParallelModel.Sdk.ML.Pipeline.Internal;
using ParallelModel.Sdk.ML.Pipeline.Models;
using ParallelModel.Sdk.ML.Preprocessing.Models.Requests;
using ParallelModel.Sdk.ML.RandomProjection.Models.Requests;
using ParallelModel.Sdk.ML.Svm.Models.Requests;
using ParallelModel.Sdk.ML.Tree.Models.Requests;

namespace ParallelModel.Sdk.ML.Pipeline
{
    /// <summary>Provides factory methods for creating machine learning pipeline steps.</summary>
    public static partial class PipelineSteps
    {
        /// <summary>Creates a pipeline step for model selection.</summary>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep ModelSelection(
            Func<PipelineDatasetReference, string, TrainTestSplitJobSendRequestModel> createRequest,
            PipelineCallbacks? callbacks = null) =>
            new StepDescriptor("ModelSelection", "TrainTestSplit", PipelineStepKind.Selection, callbacks, async context =>
            {
                PipelineDatasetReference dataset = context.Dataset ?? throw new InvalidOperationException("Dataset has not been acquired.");
                TrainTestSplitJobSendRequestModel request = createRequest(dataset, context.OutputName(PipelinePartition.Dataset));
                ParallelModel.Sdk.ML.ModelSelection.ParallelModelModelSelectionClient moduleClient = context.Client.ModelSelectionClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                JobOperations operations = new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(dataset.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
                PipelineJobResult job = await context.RunJobAsync(PipelinePartition.Dataset, [dataset.BlobId], operations,
                    path => PipelineArtifactResolver.IsSplit(path, "train") ? ("train", PipelinePartition.Train) :
                        PipelineArtifactResolver.IsSplit(path, "test") ? ("test", PipelinePartition.Test) : ("auxiliary", PipelinePartition.Dataset),
                    ["train", "test"]).ConfigureAwait(false);
                context.Partitions = new PipelinePartitionSet(
                    PipelineArtifactResolver.Reference(PipelineArtifactResolver.Required(job.Artifacts, "train"), dataset),
                    PipelineArtifactResolver.Reference(PipelineArtifactResolver.Required(job.Artifacts, "test"), dataset));
            });

        /// <summary>Creates a pipeline step for Impute.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <param name="outputArtifact">The expected output artifact path.</param>
        /// <param name="resolveSchema">The function used to resolve the output feature schema.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep Impute<TRequest>(
            Func<PipelineArtifactReference, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null,
            string outputArtifact = "imputed.csv",
            Func<PipelineJobResult, (IReadOnlyList<string> FeatureColumns, string? TargetColumn, PipelineDataKind DataKind)>? resolveSchema = null)
            where TRequest : class, IParallelModelImputeSendRequest =>
            Transform("Impute", Algorithm<TRequest>(), outputArtifact, resolveSchema, callbacks, (context, partition) =>
            {
                TRequest request = createRequest(partition, context.OutputName(partition.Partition));
                ParallelModel.Sdk.ML.Impute.ParallelModelImputeClient moduleClient = context.Client.ImputeClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partition.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for Preprocessing.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <param name="outputArtifact">The expected output artifact path.</param>
        /// <param name="resolveSchema">The function used to resolve the output feature schema.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep Preprocessing<TRequest>(
            Func<PipelineArtifactReference, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null,
            string outputArtifact = "transformed.csv",
            Func<PipelineJobResult, (IReadOnlyList<string> FeatureColumns, string? TargetColumn, PipelineDataKind DataKind)>? resolveSchema = null)
            where TRequest : class, IParallelModelPreprocessingSendRequest =>
            Transform("Preprocessing", Algorithm<TRequest>(), outputArtifact, resolveSchema, callbacks, (context, partition) =>
            {
                TRequest request = createRequest(partition, context.OutputName(partition.Partition));
                ParallelModel.Sdk.ML.Preprocessing.ParallelModelPreprocessingClient moduleClient = context.Client.PreprocessingClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partition.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for FeatureExtraction.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="outputArtifact">The expected output artifact path.</param>
        /// <param name="resolveSchema">The function used to resolve the output feature schema.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep FeatureExtraction<TRequest>(
            Func<PipelineArtifactReference, string, TRequest> createRequest,
            string outputArtifact,
            Func<PipelineJobResult, (IReadOnlyList<string> FeatureColumns, string? TargetColumn, PipelineDataKind DataKind)> resolveSchema,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelFeatureExtractionSendRequest =>
            Transform("FeatureExtraction", Algorithm<TRequest>(), outputArtifact, resolveSchema, callbacks, (context, partition) =>
            {
                TRequest request = createRequest(partition, context.OutputName(partition.Partition));
                ParallelModel.Sdk.ML.FeatureExtraction.ParallelModelFeatureExtractionClient moduleClient = context.Client.FeatureExtractionClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partition.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for RandomProjection.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="outputArtifact">The expected output artifact path.</param>
        /// <param name="resolveSchema">The function used to resolve the output feature schema.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep RandomProjection<TRequest>(
            Func<PipelineArtifactReference, string, TRequest> createRequest,
            string outputArtifact,
            Func<PipelineJobResult, (IReadOnlyList<string> FeatureColumns, string? TargetColumn, PipelineDataKind DataKind)> resolveSchema,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelRandomProjectionSendRequest =>
            Transform("RandomProjection", Algorithm<TRequest>(), outputArtifact, resolveSchema, callbacks, (context, partition) =>
            {
                TRequest request = createRequest(partition, context.OutputName(partition.Partition));
                ParallelModel.Sdk.ML.RandomProjection.ParallelModelRandomProjectionClient moduleClient = context.Client.RandomProjectionClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partition.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for FeatureSelection.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="outputArtifact">The expected output artifact path.</param>
        /// <param name="resolveSchema">The function used to resolve the output feature schema.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep FeatureSelection<TRequest>(
            Func<PipelineArtifactReference, string, TRequest> createRequest,
            string outputArtifact,
            Func<PipelineJobResult, (IReadOnlyList<string> FeatureColumns, string? TargetColumn, PipelineDataKind DataKind)> resolveSchema,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelFeatureSelectionSendRequest =>
            Transform("FeatureSelection", Algorithm<TRequest>(), outputArtifact, resolveSchema, callbacks, (context, partition) =>
            {
                TRequest request = createRequest(partition, context.OutputName(partition.Partition));
                ParallelModel.Sdk.ML.FeatureSelection.ParallelModelFeatureSelectionClient moduleClient = context.Client.FeatureSelectionClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partition.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for Decomposition.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="outputArtifact">The expected output artifact path.</param>
        /// <param name="resolveSchema">The function used to resolve the output feature schema.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep Decomposition<TRequest>(
            Func<PipelineArtifactReference, string, TRequest> createRequest,
            string outputArtifact,
            Func<PipelineJobResult, (IReadOnlyList<string> FeatureColumns, string? TargetColumn, PipelineDataKind DataKind)> resolveSchema,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelDecompositionSendRequest =>
            Transform("Decomposition", Algorithm<TRequest>(), outputArtifact, resolveSchema, callbacks, (context, partition) =>
            {
                TRequest request = createRequest(partition, context.OutputName(partition.Partition));
                ParallelModel.Sdk.ML.Decomposition.ParallelModelDecompositionClient moduleClient = context.Client.DecompositionClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partition.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for Tree.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep Tree<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelTreeSendRequest =>
            Train("Tree", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.Tree.ParallelModelTreeClient moduleClient = context.Client.TreeClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for SVM.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep Svm<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelSvmSendRequest =>
            Train("Svm", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.Svm.ParallelModelSvmClient moduleClient = context.Client.SvmClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for NeuralNetwork.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep NeuralNetwork<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelNeuralNetworkSendRequest =>
            Train("NeuralNetwork", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.NeuralNetwork.ParallelModelNeuralNetworkClient moduleClient = context.Client.NeuralNetworkClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for LinearModel.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep LinearModel<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelLinearModelSendRequest =>
            Train("LinearModel", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.LinearModel.ParallelModelLinearModelClient moduleClient = context.Client.LinearModelClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for Ensemble.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep Ensemble<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelEnsembleSendRequest =>
            Train("Ensemble", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.Ensemble.ParallelModelEnsembleClient moduleClient = context.Client.EnsembleClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for NaiveBayes.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep NaiveBayes<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelNaiveBayesSendRequest =>
            Train("NaiveBayes", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.NaiveBayes.ParallelModelNaiveBayesClient moduleClient = context.Client.NaiveBayesClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for Neighbors.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep Neighbors<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelNeighborsSendRequest =>
            Train("Neighbors", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.Neighbors.ParallelModelNeighborsClient moduleClient = context.Client.NeighborsClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for GaussianProcess.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep GaussianProcess<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelGaussianProcessSendRequest =>
            Train("GaussianProcess", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.GaussianProcess.ParallelModelGaussianProcessClient moduleClient = context.Client.GaussianProcessClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for KernelRidge.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep KernelRidge<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelKernelRidgeSendRequest =>
            Train("KernelRidge", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.KernelRidge.ParallelModelKernelRidgeClient moduleClient = context.Client.KernelRidgeClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Creates a pipeline step for Isotonic.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <param name="createRequest">The factory that constructs a request from the supplied pipeline inputs.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <returns>The configured pipeline step.</returns>
        public static IPipelineStep Isotonic<TRequest>(
            Func<PipelinePartitionSet, string, TRequest> createRequest,
            PipelineCallbacks? callbacks = null)
            where TRequest : class, IParallelModelIsotonicSendRequest =>
            Train("Isotonic", Algorithm<TRequest>(), callbacks, (context, partitions) =>
            {
                TRequest request = createRequest(partitions, context.OutputName(PipelinePartition.Both));
                ParallelModel.Sdk.ML.Isotonic.ParallelModelIsotonicClient moduleClient = context.Client.IsotonicClient;
                Guid modelId = context.ModelId;
                string computeSize = context.Options.ComputeSize;
                TimeSpan timeout = context.Options.ApiTimeout;
                string outputKey = context.Key(context.OutputKeyReference);
                return new JobOperations(
                    async token => await moduleClient.SendAsync(modelId, request, computeSize, context.Key(partitions.Train.EncryptionKeyReference), context.Key(partitions.Test.EncryptionKeyReference), outputKey, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.StatusAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.LogAsync(modelId, jobId, computeSize, timeout, token).ConfigureAwait(false),
                    async (jobId, token) => await moduleClient.ResultAsync(modelId, jobId, computeSize, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false),
                    async (jobId, path, token) => await moduleClient.ExtractAsync(modelId, jobId, path, computeSize, outputKey, outputKey, timeout: timeout, cancellationToken: token).ConfigureAwait(false));
            });

        /// <summary>Derives the algorithm identifier from the request type name.</summary>
        /// <typeparam name="TRequest">The type of the job submission request.</typeparam>
        /// <returns>The algorithm name derived from the request type.</returns>
        private static string Algorithm<TRequest>() => typeof(TRequest).Name.Replace("JobSendRequestModel", "", StringComparison.Ordinal);

        /// <summary>Creates a transformation step using the specified artifact and job operations.</summary>
        /// <param name="module">The module identifier for the step.</param>
        /// <param name="algorithm">The algorithm identifier for the step.</param>
        /// <param name="outputArtifact">The expected output artifact path.</param>
        /// <param name="resolveSchema">The function used to resolve the output feature schema.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <param name="operations">The delegates used to execute the job operations.</param>
        /// <returns>The configured pipeline step.</returns>
        private static IPipelineStep Transform(string module, string algorithm, string outputArtifact,
            Func<PipelineJobResult, (IReadOnlyList<string> FeatureColumns, string? TargetColumn, PipelineDataKind DataKind)>? resolveSchema,
            PipelineCallbacks? callbacks, Func<RunContext, PipelineArtifactReference, JobOperations> operations) =>
            new StepDescriptor(module, algorithm, PipelineStepKind.Transformation, callbacks, async context =>
            {
                PipelinePartitionSet partitions = context.Partitions!;
                PipelineArtifactReference train = await RunPartitionAsync(partitions.Train).ConfigureAwait(false);
                PipelineArtifactReference test = await RunPartitionAsync(partitions.Test).ConfigureAwait(false);
                context.Partitions = new PipelinePartitionSet(train, test);

                async Task<PipelineArtifactReference> RunPartitionAsync(PipelineArtifactReference partition)
                {
                    PipelineJobResult job = await context.RunJobAsync(partition.Partition, [partition.BlobId], operations(context, partition),
                        path => (PipelineArtifactResolver.Named(path, outputArtifact) ? "dataset" : "auxiliary", partition.Partition),
                        ["dataset"]).ConfigureAwait(false);
                    PipelineDatasetReference schema = PipelineArtifactResolver.Schema(partition);
                    if (resolveSchema is not null)
                    {
                        var outputSchema = resolveSchema(job);
                        schema = schema with
                        {
                            FeatureColumns = RunContext.Freeze(outputSchema.FeatureColumns),
                            TargetColumn = outputSchema.TargetColumn,
                            DataKind = outputSchema.DataKind
                        };
                    }
                    return PipelineArtifactResolver.Reference(PipelineArtifactResolver.Required(job.Artifacts, "dataset"), schema);
                }
            });

        /// <summary>Creates a model training step using the supplied job operations.</summary>
        /// <param name="module">The module identifier for the step.</param>
        /// <param name="algorithm">The algorithm identifier for the step.</param>
        /// <param name="callbacks">The optional callbacks associated with the operation or step.</param>
        /// <param name="operations">The delegates used to execute the job operations.</param>
        /// <returns>The configured pipeline step.</returns>
        private static IPipelineStep Train(string module, string algorithm, PipelineCallbacks? callbacks,
            Func<RunContext, PipelinePartitionSet, JobOperations> operations) =>
            new StepDescriptor(module, algorithm, PipelineStepKind.Training, callbacks, async context =>
            {
                PipelinePartitionSet partitions = context.Partitions!;
                if (partitions.Train.BlobId == partitions.Test.BlobId ||
                    partitions.Train.FileFormat != partitions.Test.FileFormat ||
                    !partitions.Train.FeatureColumns.SequenceEqual(partitions.Test.FeatureColumns, StringComparer.Ordinal) ||
                    partitions.Train.TargetColumn != partitions.Test.TargetColumn)
                    throw new InvalidOperationException("Training requires distinct partitions with the same ordered schema.");
                PipelineJobResult job = await context.RunJobAsync(PipelinePartition.Both,
                    [partitions.Train.BlobId, partitions.Test.BlobId], operations(context, partitions),
                    path => (PipelineArtifactResolver.Named(path, "model.joblib") ? "model" : "auxiliary", PipelinePartition.Both),
                    ["model"]).ConfigureAwait(false);
                PipelineExtractedArtifact model = PipelineArtifactResolver.Required(job.Artifacts, "model");
                bool transformed = context.Steps.Any(step => step.Module != "ModelSelection" && step.Module != "Dataset");
                context.Model = new PipelineModelReference(model.BlobId, model.ArtifactPath, module, algorithm,
                    model.SourceJobId, partitions.Train.FeatureColumns, partitions.Train.DataKind, partitions.Train.TargetColumn,
                    model.EncryptionKeyReference, Array.Empty<PipelineExtractedArtifact>(), !transformed);
            });
    }
}