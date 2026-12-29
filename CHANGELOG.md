# Changelog

The changes of the EcoreNetto packages. The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the packages follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

The packages are versioned independently, so the changes are grouped by package. A release has a heading for each package that it publishes, with the version of that package. The notes of the releases before 9.0.0 are on the [releases page](https://github.com/STARIONGROUP/EcoreNetto/releases).

## [Unreleased]

## [10.0.0] - 2026-12-29

### ECoreNetto [10.0.0]

- [Add] `EAnnotation.Contents`: the elements inside an annotation, such as the `duplicates` in the UML2 metamodels. `Resource.AllContents()` has the ones with a name too. A type or other reference of these elements that can't be found, also because another file can't be loaded, is recorded in `Resource.Errors` and does not stop the load. Other invalid data, such as a bound that is not a number, does. The container of such an element is the annotation, so properties such as `EStructuralFeature.EContainingClass` and `EClassifier.EPackage` are `null`; fixes #143
- [Add] resolve references to an annotation, to an element inside it and to one of its details, such as `#//Namespace/%duplicates%/ownedMember`. A detail is an `EStringToStringMapEntry`; fixes #143
- [Add] resolve references to a generic type, such as `#//Class/feature/@eGenericType` and `@eTypeArguments.0`; #143
- [Update] a classifier or feature without an `xsi:type`, and an annotation with the same detail key twice, stop the load with an `InvalidOperationException` that names the element, and are recorded in `Resource.Errors`. They gave a `NullReferenceException` and an `ArgumentException` before; #143
- [Fix] record an error for every reference that can't be resolved, also for a reference without the name of a file, such as the `xmi:id` in `#missing-id`, and in a file without an extension; #143
- [Fix] an object that is set at the position it already has in a `ContainerList` stays there, and the next object is no longer lost; #143
- [Fix] `ContainerList.AddRange` removes the objects from their previous list, and a type parameter or generic type can be moved to another container. The first left them in both lists, the second threw an exception; #143
- [Fix] resolve the references of an annotation to features and operations, such as `#//Element/ownedElement`. `EAnnotation.References` did not have them, and each one was recorded as an error; fixes #143
- [Fix] resolve a reference with a number to a feature with the same name as an operation, such as `#//Package/ownedType.1`. The load stopped before; fixes #143
- [Fix] calculate `ETypedElement.Many`, `ETypedElement.Required` and `EReference.IsContainer` as EMF does, from the bounds, the opposite and, for an attribute with the type `EFeatureMapEntry`, the type. They were almost always `false`. **Changed values:** a template or code generator that uses these properties can give different output. The attributes `many`, `required` and `container` in an .ecore file are ignored; fixes #116
- [Fix] `EClassifier.InstanceClassName` and `EClassifier.InstanceTypeName` set each other, as in EMF. With only an `instanceTypeName` such as `java.util.List<T>`, the `InstanceClassName` is `java.util.List`, and with only an `instanceClassName` the `InstanceTypeName` is the same. When a file has both, the last one is used. **Changed values:** one of the two was `null` before; #116
- [Update] the built-in type `EFeatureMapEntry` has its `InstanceClassName` and `InstanceTypeName`; #116
- [Add] `ResourceSet.UriMap` maps an address, or the start of an address such as `platform:/plugin/org.example/`, to a file or folder. A relative path between plug-ins is also resolved when their folders are in different places; fixes #118
- [Add] resolve the built-in Ecore types with the address `platform:/plugin/org.eclipse.emf.ecore/model/Ecore.ecore`, without a mapping. In a mapped folder, also with the relative path between plug-ins; #118
- [Update] record an error that names the address when a reference has an address without a mapping, also in an annotation; #118
- [Update] the message of the `InvalidOperationException` for a reference that can't be resolved also has the cause, such as the path of a file that does not exist; #118
- [Fix] resolve a reference to a type parameter of an operation; fixes #119
- [Fix] resolve references to names with escaped characters, such as `#//EClass%202`; fixes #119
- [Fix] ignore extra spaces, an empty value, and the type in front of a reference such as `ecore:EDataType`, in every attribute with references; fixes #119
- [Fix] resolve the references of a file with a space, `%` or `#` in its name to its own elements; #119
- [Fix] resolve references to files in other folders, also with escaped characters in the path; fixes #117
- [Fix] ignore the case of Windows file paths when a resource is looked up in a `ResourceSet`, so that a file is not loaded twice; #117
- [Update] record a reference that can't be resolved in the `Errors` of the file that has the reference; #117
- [Fix] load a resource that is registered in the `ResourceSet` but not loaded when another file refers to it; #122
- [Fix] a `Resource` can be loaded again after a failed load or after `UnLoad`. After a failed load `AllContents()` is empty, and `UnLoad` also unloads the resources that refer to the unloaded resource; #122
- [Update] `Resource.Load` throws an `InvalidOperationException` and records an error when elements, or files that refer to each other, are nested too deeply for the current thread; #122
- [Update] create the text of `Identifier` when it is requested. The text is unchanged, but `Identifier` returns a new string on each call; #122
- [Update] visit the super types iteratively in `EClass.AllEStructuralFeatures`. The order of the features is unchanged; #121
- [Update] the release notes of the package are a link to `CHANGELOG.md`; #124

### ECoreNetto.Extensions [10.0.0]

- [Add] `QueryCSharpTypeName` gives the C# type of an `EClassifier` or `ETypedElement`, from the name of the type or of its Java type. A type without a mapping gives its own name; fixes #140
- [Add] `ClassifierExtensions.AddOrOverwriteCSharpTypeMappings` and `ResetCSharpTypeMappingsToDefault` change the mappings to C# types, for the whole program; #140
- [Fix] `QueryDocumentation` and `QueryRawDocumentation` return an empty result for empty documentation. They threw an `ArgumentException` before; #126
- [Update] `QueryTypeName` returns the name of the type parameter, such as `T`, for a feature with a type parameter as its type. It returned `null` before; #126
- [Update] `QueryIsEnumerable` returns `ETypedElement.Many`. An attribute with the type `EFeatureMapEntry` and an upper bound of 1 is now enumerable, and no longer nullable for `QueryIsNullable`; #116
- [Fix] `QueryAnchorId` returns different anchors for files with the same name in different folders; #117
- [Update] visit the sub packages iteratively in `QueryPackages`. The order is unchanged; #122
- [Update] `QueryTypeHierarchy` returns a super type that is inherited through more than one path once, at its first position; #121
- [Update] the release notes of the package are a link to `CHANGELOG.md`; #124
- [Update] HtmlAgilityPack to 1.13.2; #136

### ECoreNetto.HandleBars [10.0.0]

- [Add] the helper `CSharp.TypeName` gives the C# type of an `EClassifier` or `ETypedElement`; #140
- [Fix] the helpers `Parameter.WriteTypeAndName` and `TypedElement.WriteReturnType` write the name of the type parameter, such as `T`, for a parameter or operation with a type parameter as its type. They wrote `void` before; #126
- [Update] the helper `StructuralFeature.QueryTypeName` writes the name of the type parameter for a feature with a type parameter as its type; #126
- [Update] the helpers `StructuralFeature.QueryIsEnumerable` and `StructuralFeature.IsEnumerable` treat an attribute with the type `EFeatureMapEntry` and an upper bound of 1 as enumerable; #116
- [Update] the release notes of the package are a link to `CHANGELOG.md`; #124

### ECoreNetto.Reporting [10.0.0]

- [Add] the HTML and Markdown reports show the C# type of the primitive types; #140
- [Fix] the Markdown report has a section "Primitive Types", with the data types that have an `InstanceClassName`. They were missing; #140
- [Fix] `ModelInspector` and the Excel report no longer fail on a feature without a type. The inspection shows `(no type)`, and the Excel report leaves the type empty; fixes #126
- [Fix] the reports no longer fail on empty documentation, and the HTML report no longer fails on a class without a name; #126
- [Update] all reports show the name of the type parameter, such as `T`, for a feature with a type parameter as its type. The HTML report also does this for operations and their parameters; #126
- [Update] a data type with only an `instanceTypeName` is a primitive type, as it already was with an `instanceClassName`. The HTML and Markdown reports show it under "Primitive Types"; #116
- [Add] `UriMap` on the report generators maps addresses such as `platform:/plugin/org.example/` to files or folders. **Breaking** for code that implements `IReportGenerator`, `IHtmlReportGenerator`, `IMarkdownReportGenerator`, `IXlReportGenerator` or `IModelInspector` itself: these interfaces have the new member `UriMap`; #118
- [Update] visit the sub packages iteratively in `ModelInspector`. The result is unchanged; #122
- [Update] the release notes of the package are a link to `CHANGELOG.md`; #124
- [Update] ClosedXML to 0.105.1, Svg to 3.4.8 and System.IO.Packaging to 10.0.16; #136

### ECoreNetto.Tools [10.0.0]

- [Add] option `--uri-map` (`-m`) maps an address such as `platform:/plugin/org.example/` to a file or folder; #118
- [Update] the release notes of the package are a link to `CHANGELOG.md`; #124
- [Update] Autofac.Extensions.DependencyInjection to 12.0.0, Microsoft.Extensions.Hosting and Microsoft.Extensions.Http to 10.0.16, Serilog.Sinks.File to 8.0.0 and System.CommandLine to 2.0.16; #136, #138

## [9.0.1] - 2026-12-17

### ECoreNetto.HandleBars [9.0.1]

- [Security] override the transitive System.Private.Uri to 4.3.2 (CVE-2019-0657, CVE-2019-0981); fixes #114

### ECoreNetto.Reporting [9.0.1]

- [Update] depends on ECoreNetto.HandleBars 9.0.1 (System.Private.Uri 4.3.2); #114

### ECoreNetto.Tools [9.0.1]

- [Update] depends on ECoreNetto.Reporting 9.0.1; ECoreNetto.Tools.exe with build provenance attestation; #114

## [9.0.0] - 2026-07-06

### ECoreNetto [9.0.0]

- [Add] tests for ContainmentUpdater and EcoreObjectFactory; fix EEnumLiteral removal and EStringToStringMapEntry; fixes #52
- [Update] enable nullable reference types solution-wide; resolve all nullable warnings; fixes #49
- [Fix] harden ECore XML parsing against XXE (prohibit DTDs, null XmlResolver); #29
- [Fix] Guard unsafe casts on GetEObject(...) results; fixes #32
- [Feature] Populate Resource.Errors with diagnostics during parse; fixes #35
- [Fix] validate attribute values before parsing; fixes #37
- [Feature] implement Resource.GetURIFragment as the inverse of GetEObject; fixes #76
- [Feature] implement EObject.EClass() (return the meta class); fixes #10
- [Feature] add error handling around parse/load; fixes #36
- [Fix] honor loadOnDemand in ResourceSet.Resource; fixes #39
- [Fix] resolve cross-file .ecore references when file name differs from package name; fixes #79
- [Fix] guarantee Resource.GetEObject terminates on unresolvable fragments; fixes #80
- [Fix] remove static TopPackageName and harden URI-based reference handling; fixes #31
- [Fix] populate Resource.Contents on load and dedup ResourceSet.CreateResource; fixes #82, fixes #84
- [Fix] resolve built-in Ecore types by exact key; fixes #83
- [Fix] disambiguate duplicate ENamedElement identifiers so overloaded EOperations load; fixes #96
- [Feature] read Ecore generics and operation exceptions; fixes #97
- [Fix] resolve references into the XMLType namespace; fixes #98
- [Feature] read eKeys/instanceTypeName/literal/annotation references and unwrap xmi:XMI; fixes #99
- [Feature] resolve positional @feature.index and bare xmi:id URI fragments; fixes #106
- [Feature] Bring the HTML report generator to parity with uml4net; fixes #112

### ECoreNetto.Extensions [9.0.0]

- [Fix] add guard/null checks in HandleBars helpers and extensions; correct NameEqualsEnclosingType arity; fixes #45
- [Update] enable nullable reference types solution-wide; resolve all nullable warnings; fixes #49
- [Feature] Bring the HTML report generator to parity with uml4net; fixes #112

### ECoreNetto.HandleBars [9.0.0]

- [Fix] add guard/null checks in HandleBars helpers and extensions; correct NameEqualsEnclosingType arity; fixes #45
- [Feature] Bring the HTML report generator to parity with uml4net; fixes #112

### ECoreNetto.Reporting [9.0.0]

- [Update] enable nullable reference types solution-wide; resolve all nullable warnings; fixes #49
- [Fix] write Excel info-sheet ns-uri to its own row so ns-prefix is not overwritten; fixes #30
- [Feature] Consolidate duplicated ResourceLoader into shared Reporting implementation; fixes #44
- [Fix] Resolve cross-file .ecore references when file name differs from package name; fixes #79
- [Feature] Bring the HTML report generator to parity with uml4net; fixes #112

### ECoreNetto.Tools [9.0.0]

- [Update] enable nullable reference types solution-wide; resolve all nullable warnings; fixes #49
- [Fix] correct copy-paste XML-doc errors in report commands/generators; rename generatedHtml; fixes #43
- [Make] ReportHandler properly async and testable; fixes #41
- [Fix] make VersionChecker URL/timeout configurable, improve logging, and parse tags safely; fixes #33
- [Feature] Bring the HTML report generator to parity with uml4net; fixes #112
- [Feature] Generate a single combined report across multiple .ecore files; #113

[Unreleased]: https://github.com/STARIONGROUP/EcoreNetto/compare/10.0.0...development
[10.0.0]: https://github.com/STARIONGROUP/EcoreNetto/compare/9.0.1...10.0.0
[9.0.1]: https://github.com/STARIONGROUP/EcoreNetto/compare/9.0.0...9.0.1
[9.0.0]: https://github.com/STARIONGROUP/EcoreNetto/compare/8.0.1...9.0.0
