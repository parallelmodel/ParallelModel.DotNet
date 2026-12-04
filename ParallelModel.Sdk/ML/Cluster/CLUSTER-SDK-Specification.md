# Cluster SDK verification

Generated from Cluster contracts, ClusterController, all 11 job/send examples and Svm SDK reference. Copy Cluster into ParallelModel.Sdk/ML/.

## Send overloads
Train-only (Input1, Output1): AgglomerativeClustering, DBSCAN, HDBSCAN, OPTICS, SpectralClustering.

Train/test (Input1, Input2, Output1): AffinityPropagation, Birch, BisectingKMeans, KMeans, MeanShift, MiniBatchKMeans.

The overloads reject mismatched request types; no Input2 header is sent for train-only. Base64 keys must decode to 32 bytes. All methods retain the reference compute-size convention.

## Verification
- 11 active request contracts and 11 matching examples.
- Static example field-name and train/test presence comparison: HDBSCAN: example extra ['evaluation'], missing []; KMeans: example extra ['evaluation', 'random_state', 'shuffle', 'test_size'], missing []; MeanShift: example extra ['evaluation', 'random_state', 'shuffle', 'test_size'], missing []; MiniBatchKMeans: example extra ['evaluation', 'random_state', 'shuffle', 'test_size'], missing []; OPTICS: example extra ['evaluation'], missing []; SpectralClustering: example extra ['evaluation'], missing []. All examples omit the output artifact_contract_version default (2.0), retained from contract.
- Public request fields, nested classes, types, validation and defaults copied from active contracts; server-only fields and methods removed.
- Routes checked against controller: send, cancel, status, log, result, artifact/extract, artifact/{blobId}/download. Result default cluster_blob_uploaded / result.json; extraction filename required by SDK, controller default model/model.joblib.
- JSON responses remain JsonElement; binary downloads follow SVM transport. DataAnnotations retained but not recursively executed by SendAsync.
- Full SDK root/facade and transport not provided: registration, region/authentication, actual serialization, compilation and live integration not verified. No build or live test claimed.
