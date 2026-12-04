using ParallelModel.Sdk.ML.Pipeline.Models;
using ParallelModel.Sdk.ML.Predict.Models.Requests;
using System.Text.Json;

namespace ParallelModel.Sdk.ML.Pipeline.Internal;

internal static class PipelinePredictionExecutor
{
    internal static async Task ExecuteAsync(RunContext context, string inferenceType, JsonElement[][] rows,
        PipelinePredictionInputKind inputKind, int requestTimeoutSeconds)
    {
        var model = context.Model ?? throw new InvalidOperationException("Prediction requires a trained model.");
        if (!PipelineArtifactResolver.Named(model.ArtifactPath, "model.joblib"))
            throw new InvalidOperationException("Prediction requires a direct model.joblib artifact.");
        if (inputKind == PipelinePredictionInputKind.Raw && !model.AcceptsRawInput)
            throw new NotSupportedException("Raw prediction input requires fitted transformation replay, which is not supported.");
        string dataType = model.DataKind switch
        {
            PipelineDataKind.Numeric => "numeric",
            PipelineDataKind.Text => "text",
            _ => throw new NotSupportedException("The existing Predict SDK supports numeric or text input only.")
        };
        var mappedRows = new List<Dictionary<string, JsonElement>>();
        foreach (var row in rows)
        {
            if (row.Length != model.FeatureColumns.Count)
                throw new InvalidOperationException("Prediction input width does not match the trained model feature count.");
            var mapped = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
            for (int index = 0; index < row.Length; index++)
                mapped.Add(model.FeatureColumns[index], row[index]);
            mappedRows.Add(mapped);
        }
        var request = new PredictJobSendRequestModel
        {
            ModelId = context.ModelId,
            RequestId = Guid.NewGuid(),
            Input = new() { ModelBlobId = model.ModelBlobId, ModelFilePath = null, InputValues = mappedRows,
                FeatureColumns = model.FeatureColumns.ToList(), InferenceType = inferenceType, DataType = dataType,
                InputLayout = "auto" },
            RequestTimeoutSeconds = requestTimeoutSeconds
        };
        context.Prediction = await context.RunDirectAsync(PipelineOperation.Predict, PipelinePartition.Both, [model.ModelBlobId],
            token => context.Client.PredictClient.SendAsync(context.ModelId, request, context.Key(model.EncryptionKeyReference),
                context.Options.ApiTimeout, token), validate: response => { _ = PipelineArtifactResolver.Payload(response); }).ConfigureAwait(false);
    }
}
