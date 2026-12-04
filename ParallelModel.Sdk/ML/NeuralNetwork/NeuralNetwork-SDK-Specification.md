# NeuralNetwork SDK verification

Place `NeuralNetwork/` under `ParallelModel.Sdk/ML/`.

- Active contracts and public examples: BernoulliRBM, MLPClassifier, MLPRegressor; all three matched by JSON property inventory.
- Typed nested parameter classes and active DataAnnotations/validation retained from contracts. No server-only members, evaluation, or generate_graphs fields. Both blob IDs required for all algorithms; target_column only for MLP models.
- Output artifact_contract_version defaults to 2.0 per contract; examples omit it.
- Client follows SVM signatures and transport. Controller routes checked: POST send/cancel/extract; GET status/log/result/download. Result and extract use eventType=neural_network_blob_uploaded, result filename defaults to result.json; extract filename remains required by SDK convention (server default model.joblib).
- Encryption: send Input1/Input2/Output1, result/download Input1, extract Input1/Output1; cancel/status/log none. Compute header retained on all calls as in SVM reference, although controller explicitly requires it only for send.
- JSON responses remain JsonElement; binary downloads follow reference transport. Unused controller send blobId omitted because route has no blobId.
- Root SDK registration, region/authentication, serializer runtime, compilation and live tests not verified: full SDK project and dotnet CLI not supplied. Property inventory checks are static, not actual serialization tests. DataAnnotations are not recursively executed by the reference SendAsync.
