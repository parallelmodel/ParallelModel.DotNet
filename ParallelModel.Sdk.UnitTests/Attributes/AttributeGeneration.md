# ParallelModel SDK — ML Integration Test Attribute Generation

## 1. Purpose

Use this guide to generate reusable C# attributes for ML integration tests in `ParallelModel.Sdk.UnitTests`. Each attribute describes a particular upstream pipeline configuration and provides a reusable mechanism for expanding those configurations into xUnit `TheoryData` rows for a downstream test module.

The reference implementation is `FeatureSelectionAttribute.cs`. Its pattern is a sealed method-level attribute with a primary constructor, immutable properties, reflection-based attribute discovery, configuration deduplication, and dataset-specific algorithm expansion through a callback.

## 2. Required inputs

Before generating an attribute, inspect the supplied integration test class and any related existing attribute classes, cache helpers or SDK contracts supplied with the request. Extract the following:

| Input | What to extract |
|---|---|
| Existing test class | Test class name, namespace, `Run` method signature, `[Theory]` and `[MemberData]` declarations |
| Existing attribute or inline entries | Pipeline configuration fields, their order and exact values |
| Upstream pipeline stage | Which stage produces the input artifacts for the current test |
| Existing request generation | Algorithm lists, dataset-to-algorithm mappings, filtering rules and ordering |
| Cache/helper usage, if provided | Configuration keys and exact names expected by existing helpers |
| SDK request models, if provided | Supported algorithms and constraints when validating existing combinations |

Do not invent datasets, algorithm identifiers, artifact names or cache keys. Preserve existing valid test combinations unless an explicit change is requested. If information is missing, identify the limitation instead of silently adding assumptions.

## 3. File and namespace structure

```text
ParallelModel.Sdk.UnitTests/
├── Attributes/
│   ├── DatasetAttribute.cs
│   ├── ModelSelectionAttribute.cs
│   ├── ImputeAttribute.cs
│   ├── PreprocessingAttribute.cs
│   ├── FeatureSelectionAttribute.cs
│   └── <Stage>Attribute.cs
├── Helpers/
└── ML.<Module>.cs
```

The tree is an illustrative convention; not every listed attribute is required or necessarily exists in the current project.

- Place each generated attribute in `Attributes/<Stage>Attribute.cs`.
- Use `namespace ParallelModel.Sdk.UnitTests.Attributes`.
- Use one public sealed attribute class per file.
- Name the attribute after the upstream configuration it represents, not automatically after the consuming test module. For example, a tree training test consuming feature-selection output can use `FeatureSelectionAttribute`.
- Keep reusable attribute discovery and request expansion in the attribute class rather than duplicating that logic across test classes.
- Leave existing helpers, SDK clients and worker implementations unchanged unless explicitly requested.

## 4. Attribute contract

Use the reference implementation's C# style:

```csharp
using System;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ParallelModel.Sdk.UnitTests.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class FeatureSelectionAttribute(string dataset, string modelselection,
        string impute, string preprocessing, string featureselection) : Attribute
    {
        public string Dataset { get; } = dataset;
        public string ModelSelection { get; } = modelselection;
        public string Impute { get; } = impute;
        public string Preprocessing { get; } = preprocessing;
        public string FeatureSelection { get; } = featureselection;
    }
}
```

This constructor-only excerpt illustrates the shape; include the request-generation method in the actual generated class.

### Rules

1. Derive from `System.Attribute`.
2. Apply `[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]`.
3. Use a public sealed class and a C# primary constructor, consistent with the supplied reference.
4. Expose each constructor argument as a public get-only property.
5. Use explicit types rather than `var`, descriptive variable names, PascalCase properties, and the existing namespace/block formatting.
6. Preserve the existing parameter order and spelling where these are part of the consuming test contract.
7. Include only configuration metadata. Do not put SDK calls, HTTP operations, job execution, file access, cache access or credentials in an attribute constructor.
8. Reuse an existing attribute when its configuration contract already matches; do not create duplicate attribute classes just because a new downstream algorithm module is added.

## 5. Derive the pipeline configuration fields

The attribute should contain the configuration values needed to uniquely identify the upstream output used by the test. Do not blindly require every preceding stage; follow the actual pipeline and cache contracts.

| Upstream configuration | Illustrative constructor fields | `GetRequests` row when appending one downstream algorithm |
|---|---|---|
| Dataset | `dataset` | `dataset, algorithm` |
| Model selection | `dataset, modelselection` | `dataset, modelselection, algorithm` |
| Imputation | `dataset, modelselection, impute` | `dataset, modelselection, impute, algorithm` |
| Preprocessing | `dataset, modelselection, impute, preprocessing` | `dataset, modelselection, impute, preprocessing, algorithm` |
| Feature selection | `dataset, modelselection, impute, preprocessing, featureselection` | `dataset, modelselection, impute, preprocessing, featureselection, algorithm` |

The feature-selection row is directly supported by the supplied reference. The other rows are generalized examples, not a verified inventory of existing attribute signatures. Text pipelines, decomposition, feature extraction, clustering or alternative branches may require a different configuration chain.

### Parameter order

Keep the same order across all of the following:

```text
Attribute constructor
    → attribute properties / configuration identity
    → TheoryData generic types
    → requests.Add(...) arguments
    → Run(...) parameters
    → cache/helper arguments (where applicable)
```

For N upstream string fields and one downstream string algorithm, use N + 1 `string` generic arguments in `TheoryData`. If the existing test uses different types or additional parameters, match its real signature instead.

## 6. Reusable request generation

Implement `GetRequests` as a public static method in the attribute class. It receives the consuming test type, test method name, and a callback that returns the valid algorithms for a dataset.

### Generalized implementation template

The following is a complete illustrative implementation for a four-field preprocessing configuration. Replace the class name, fields and generic arity with the actual target configuration. If the project already has a matching `PreprocessingAttribute`, extend or reuse it rather than adding this example as a second definition.

```csharp
using System;
using System.Linq;
using System.Reflection;
using Xunit;

namespace ParallelModel.Sdk.UnitTests.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class PreprocessingAttribute(string dataset, string modelselection,
        string impute, string preprocessing) : Attribute
    {
        public string Dataset { get; } = dataset;
        public string ModelSelection { get; } = modelselection;
        public string Impute { get; } = impute;
        public string Preprocessing { get; } = preprocessing;

        public static TheoryData<string, string, string, string, string> GetRequests(
            Type testType, string methodName, Func<string, string[]> algorithmsFor)
        {
            MethodInfo method = testType.GetMethod(methodName)
                ?? throw new MissingMethodException(testType.FullName, methodName);

            TheoryData<string, string, string, string, string> requests = new();
            foreach (PreprocessingAttribute preprocessingAttribute in method
                .GetCustomAttributes<PreprocessingAttribute>()
                .DistinctBy(attribute => (attribute.Dataset, attribute.ModelSelection,
                    attribute.Impute, attribute.Preprocessing)))
            {
                foreach (string algorithm in algorithmsFor(preprocessingAttribute.Dataset))
                    requests.Add(preprocessingAttribute.Dataset, preprocessingAttribute.ModelSelection,
                        preprocessingAttribute.Impute, preprocessingAttribute.Preprocessing, algorithm);
            }

            return requests;
        }
    }
}
```

### Request-generation rules

- Resolve the test method using `testType.GetMethod(methodName)` as in the reference. This assumes an unambiguous public method; if the source uses overloads or nonpublic methods, resolve the exact signature explicitly.
- Throw `MissingMethodException` if the expected method is not found.
- Read only the corresponding attribute type using `GetCustomAttributes<TAttribute>()`.
- Deduplicate the upstream configurations with `DistinctBy`, using every field that participates in their identity. For one field, select the property directly; for multiple fields, use a tuple.
- For each unique configuration, obtain valid algorithms from the supplied resolver and append one row per algorithm.
- Preserve the algorithm resolver's ordering and existing compatibility rules. The supplied reference deduplicates configurations, not repeated algorithm names returned by the callback. If unique algorithm rows are required, explicitly deduplicate algorithms as an additional change.
- Keep the reference callback signature `Func<string, string[]>` when dataset identity is sufficient. If algorithm compatibility also depends on preprocessing, feature selection or another field, use a configuration-aware resolver (e.g. `Func<PreprocessingAttribute, string[]>`) and update callers consistently. Do not change the callback contract without a reason.
- An empty resolver result produces no rows for that configuration. Do not silently replace an empty result with every available algorithm. Preserve any explicit unsupported-dataset behavior from the original test.

## 7. Algorithm mapping and ownership

The reference keeps the configuration attribute independent of the downstream module by accepting `algorithmsFor` as a callback. This allows one attribute to serve several consumers such as Tree, SVM, Neighbors and Ensemble without hardcoding all of their algorithm lists into the same class.

### Default: retain module-specific mapping

Keep the existing mapping in its owning module or in a supplied resolver, and delegate discovery and expansion to the attribute:

```csharp
public static TheoryData<string, string, string, string, string, string> Requests =>
    FeatureSelectionAttribute.GetRequests(typeof(Tree), nameof(Run), TreeAlgorithmsFor);
```

`TreeAlgorithmsFor` is illustrative: reuse the actual mapping method name and implementation from the provided test. Do not invent a replacement mapping merely to match this example.

### Optional: move module-specific mappings into the attribute file

If the request explicitly asks to move a module's entries or resolver into the attribute, preserve the original mapping and expose a clearly named wrapper, such as `GetTreeRequests(Type testType, string methodName)`. That wrapper can call the generic `GetRequests(testType, methodName, TreeAlgorithmsFor)` using a private resolver in the attribute class. Keep the general callback-based method available to other consumers. Avoid coupling unrelated algorithm modules together unless the existing design requires it.

### Compatibility

Do not generate a Cartesian product of every dataset with every downstream algorithm by default. Retain classification/regression distinctions, text/numerical distinctions, and any stage-specific constraints found in the source. The upstream configuration is a complete tuple, not a set of independently combinable fields.

## 8. Consuming integration test

The integration test declares its upstream configurations on the `Run` method and uses a static member to expose the generated rows to xUnit.

```csharp
using ParallelModel.Sdk.UnitTests.Attributes;
using System.Threading.Tasks;
using Xunit;

namespace ParallelModel.Sdk.UnitTests
{
    public class Tree
    {
        public static TheoryData<string, string, string, string, string, string> Requests =>
            FeatureSelectionAttribute.GetRequests(typeof(Tree), nameof(Run), TreeAlgorithmsFor);

        [Theory]
        [MemberData(nameof(Requests))]
        [FeatureSelection("LoadBreastCancer", "TrainTestSplit", "SimpleImputer",
            "StandardScaler", "VarianceThreshold")]
        [FeatureSelection("LoadDiabetes", "TrainTestSplit", "SimpleImputer",
            "StandardScaler", "VarianceThreshold")]
        public async Task Run(string dataset, string modelselection, string impute,
            string preprocessing, string featureselection, string treeAlgorithm)
        {
            // Keep the existing integration test implementation here.
        }

        // Keep the existing TreeAlgorithmsFor resolver here, or delegate to its new owner.
    }
}
```

This is a structural excerpt, not a standalone executable test. The two configurations are illustrative, not validated cache entries; replace them with the exact entries from the supplied test. The resolver and original async test body must be retained in the actual implementation.

When modifying an existing test:

1. Import `ParallelModel.Sdk.UnitTests.Attributes`.
2. Preserve `[Theory]`, `[MemberData]`, and all required configuration attributes.
3. Replace inline or duplicated reflection/request-building logic with a call to the attribute's `GetRequests`.
4. Remove a nested or duplicate attribute definition only after its standalone replacement exists.
5. Preserve the test class name, `Run` signature, algorithm mapping, request payloads, cache resolution, validation, artifact directories, job lifecycle and cancellation logic unless changes are specifically requested.
6. Remove only unused imports or methods made redundant by the refactor.

## 9. Expected request expansion

For example, suppose two identical upstream configurations A and one different configuration B are declared. If the resolver returns two valid algorithms for A and one valid algorithm for B, the result is three rows:

```text
A + algorithm_1
A + algorithm_2
B + algorithm_3
```

Deduplication removes repeated configurations before expansion. For each unique configuration, the number of generated test rows equals the number of algorithms returned by its resolver. No extra upstream jobs should be created by the attribute itself.

## 10. Validation checklist

- [ ] Attribute is located in `Attributes/<Stage>Attribute.cs` and uses the correct namespace.
- [ ] Attribute targets methods and supports multiple declarations.
- [ ] Constructor fields and get-only properties match the actual upstream configuration.
- [ ] Attribute class and helper names do not collide with existing definitions.
- [ ] `TheoryData` types, arity and ordering match `Run` exactly.
- [ ] `requests.Add(...)` includes every required configuration field followed by the downstream algorithm (or follows the original signature if different).
- [ ] Reflection resolves the intended test method and fails clearly when missing.
- [ ] Repeated identical configurations are deduplicated using the complete configuration identity.
- [ ] Dataset/algorithm compatibility and original test cases are preserved.
- [ ] xUnit can discover the public static `MemberData` source.
- [ ] No existing SDK, worker or shared helper logic is changed unnecessarily.
- [ ] Project builds with its existing language version, target framework and xUnit package.
- [ ] Test discovery returns the intended set of rows, including checks for duplicate configurations, different configurations, missing methods and empty algorithm lists.

Where a runnable project is available, verify with `dotnet build` and `dotnet test --list-tests`, then run the relevant tests in an appropriately configured integration environment. Do not report successful compilation or execution if only source files were generated.

## 11. Required generation output

Return the complete generated files, not only snippets:

```text
Attributes/<Stage>Attribute.cs
ML.<Module>.cs                 # when the consuming test is supplied and needs updating
```

If several tests share the attribute, update only the supplied/requested consumers. Preserve the rest of the project. Explain any changed mapping, assumptions, unavailable dependencies or unverified compilation.

## 12. Reusable generation prompt

Use this instruction with the relevant existing C# test files and attribute definitions:

> Generate or reuse the appropriate C# integration-test attribute for the supplied ParallelModel SDK test module, following this attribute-generation guide. Identify the actual upstream pipeline configuration, preserve its fields and order, and place the attribute and reusable request-generation methods in `Attributes/<Stage>Attribute.cs` under `ParallelModel.Sdk.UnitTests.Attributes`. Use a sealed method-level attribute, allow multiple declarations, use primary-constructor parameters and public get-only properties, and use explicit C# types without `var`. Implement reflection-based `GetRequests`, deduplicate the full upstream configuration and expand valid downstream algorithms using the original mapping. Match `TheoryData` arity and argument order to the existing `Run` method. Move module-specific entries or resolvers only when requested, preserving existing test cases. Update the consuming test's `MemberData` source to delegate to the attribute. Do not modify SDK clients, workers, shared helpers, cache logic or job execution unless explicitly requested. Return complete generated or modified files and identify any assumptions or validation limitations.

---

Reference: supplied `FeatureSelectionAttribute(1).cs`. Sections extending the pattern to other stages, optional resolver placement, and validation are generalized recommendations; they are not claims about unseen project files. The examples were not compiled against the full SDK solution.
