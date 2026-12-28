// ------------------------------------------------------------------------------------------------
// <copyright file="RepeatedLoadTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Tests.Resource
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Runtime.ExceptionServices;
    using System.Threading;
    using System.Xml;

    using ECoreNetto.Resource;

    using Microsoft.Extensions.Logging;

    using Moq;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests that verify that a <see cref="Resource"/> can be loaded again after a failed load or after it is unloaded.
    /// </summary>
    [TestFixture]
    public class RepeatedLoadTestFixture
    {
        private const int SmallStackInKilobytes = 512;

        private const int LargeStackInKilobytes = 64 * 1024;

        private const string UnresolvedReference = "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Wrong\" eSuperTypes=\"#//DoesNotExist\"/>";

        private static readonly string TooManyLevels =
            string.Concat(Enumerable.Repeat("<eAnnotations source=\"s\">", 5000)) + string.Concat(Enumerable.Repeat("</eAnnotations>", 5000));

        private DirectoryInfo directory = null!;

        private ResourceSet resourceSet = null!;

        [SetUp]
        public void SetUp()
        {
            this.directory = Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}"));
            this.resourceSet = new ResourceSet();
        }

        [TearDown]
        public void TearDown()
        {
            this.directory.Delete(true);
        }

        [Test]
        public void Verify_that_a_resource_can_be_loaded_with_a_larger_stack_after_a_failed_load([Values] bool unLoad)
        {
            var resource = this.CreateResource("model", Class("B") + Class("A", "#//B") + TooManyLevels);

            Assert.That(() => RunOnThread(SmallStackInKilobytes, () => resource.Load(null)), Throws.InvalidOperationException);

            Assert.Multiple(() =>
            {
                Assert.That(resource.IsLoaded(), Is.False);
                Assert.That(resource.AllContents(), Is.Empty);
                Assert.That(resource.Errors.Count(), Is.EqualTo(1));
            });

            if (unLoad)
            {
                resource.UnLoad();
            }

            var package = RunOnThread(LargeStackInKilobytes, () => resource.Load(null));

            Assert.Multiple(() =>
            {
                Assert.That(Class(package, "A").ESuperTypes.Single(), Is.SameAs(Class(package, "B")));
                Assert.That(resource.AllContents().Select(x => x.Identifier), Is.EqualTo(new[] { "model.ecore#/", "model.ecore#//B", "model.ecore#//A" }));
                Assert.That(resource.Errors, Is.Empty);
                Assert.That(resource.IsLoaded(), Is.True);
            });
        }

        [Test]
        public void Verify_that_a_resource_can_be_loaded_after_its_file_is_corrected()
        {
            var resource = this.CreateResource("model", "<eClassifiers xsi:type=\"ecore:EClass\" xmi:id=\"_b\" name=\"B\"/>" + UnresolvedReference);

            Assert.That(() => resource.Load(null), Throws.InvalidOperationException);
            Assert.That(resource.GetEObject("_b"), Is.Null);

            this.CreateResource("model", "<eClassifiers xsi:type=\"ecore:EClass\" xmi:id=\"_b\" name=\"B\"/>" + Class("A", "_b"));

            var package = resource.Load(null);

            Assert.That(Class(package, "A").ESuperTypes.Single(), Is.SameAs(Class(package, "B")));
        }

        [Test]
        public void Verify_that_a_resource_can_be_loaded_again_after_it_is_unloaded()
        {
            var resource = this.CreateResource("model", Class("B") + Class("A", "#//B"));
            var firstPackage = resource.Load(null);

            resource.UnLoad();

            Assert.That(resource.AllContents(), Is.Empty);

            var secondPackage = resource.Load(null);

            Assert.Multiple(() =>
            {
                Assert.That(secondPackage, Is.Not.SameAs(firstPackage));
                Assert.That(secondPackage.Identifier, Is.EqualTo("model.ecore#/"));
                Assert.That(Class(secondPackage, "A").ESuperTypes.Single(), Is.SameAs(Class(secondPackage, "B")));
            });
        }

        [Test]
        public void Verify_that_too_many_levels_in_a_referenced_file_are_recorded_on_that_file_and_that_both_can_be_loaded_again()
        {
            var inner = this.CreateResource("inner", Class("Base") + Class("B", "#//Base") + TooManyLevels);
            var outer = this.CreateResource("outer", Class("A", "inner.ecore#//B"));

            Assert.That(
                () => RunOnThread(SmallStackInKilobytes, () => outer.Load(null)),
                Throws.InvalidOperationException.With.Message.Contains("nested too deeply").And.Message.Contains("inner.ecore"));

            Assert.That(inner.Errors.Single().Location, Is.EqualTo(inner.URI.AbsoluteUri));

            var package = RunOnThread(LargeStackInKilobytes, () => outer.Load(null));
            var b = Class(package, "A").ESuperTypes.Single();

            Assert.Multiple(() =>
            {
                Assert.That(inner.IsLoaded(), Is.True);
                Assert.That(inner.Errors, Is.Empty);
                Assert.That(b, Is.SameAs(Class((EPackage)inner.Contents.Single(), "B")));
                Assert.That(b.ESuperTypes.Single().Name, Is.EqualTo("Base"));
            });
        }

        [Test]
        public void Verify_that_a_file_that_was_loaded_along_with_a_failed_load_refers_to_the_new_objects_after_the_next_load()
        {
            // 'other' and 'first' refer to each other. 'other' is loaded completely before 'first' fails on 'wrong'
            var first = this.CreateResource("first", Class("A", "other.ecore#//B") + Class("C", "wrong.ecore#//Wrong"));
            var other = this.CreateResource("other", Class("B", "first.ecore#//A"));
            this.CreateResource("wrong", UnresolvedReference);

            Assert.That(() => first.Load(null), Throws.InvalidOperationException);
            Assert.That(other.IsLoaded(), Is.False);

            this.CreateResource("wrong", Class("Wrong"));

            var package = first.Load(null);
            var a = Class(package, "A");

            Assert.Multiple(() =>
            {
                Assert.That(a.ESuperTypes.Single().ESuperTypes.Single(), Is.SameAs(a));
                Assert.That(other.IsLoaded(), Is.True);
            });
        }

        [Test]
        public void Verify_that_files_that_refer_to_each_other_are_consistent_after_one_is_unloaded_and_loaded_again()
        {
            var first = this.CreateResource("first", Class("A", "other.ecore#//B"));
            var other = this.CreateResource("other", Class("B", "first.ecore#//A"));
            first.Load(null);

            first.UnLoad();

            Assert.That(other.IsLoaded(), Is.False);

            var a = Class(first.Load(null), "A");

            Assert.Multiple(() =>
            {
                Assert.That(a.ESuperTypes.Single().ESuperTypes.Single(), Is.SameAs(a));
                Assert.That(a.ESuperTypes.Single(), Is.SameAs(Class((EPackage)other.Contents.Single(), "B")));
            });
        }

        [Test]
        public void Verify_that_only_the_files_that_refer_to_an_unloaded_file_are_unloaded_with_it()
        {
            // outer -> middle -> inner -> referenced
            var referenced = this.CreateResource("referenced", Class("D"));
            var inner = this.CreateResource("inner", Class("C", "referenced.ecore#//D"));
            var middle = this.CreateResource("middle", Class("B", "inner.ecore#//C"));
            var outer = this.CreateResource("outer", Class("A", "middle.ecore#//B"));
            var separate = this.CreateResource("separate", Class("E"));

            outer.Load(null);
            separate.Load(null);

            // a lookup by the caller does not make the content of 'separate' refer to 'inner'
            Assert.That(separate.GetEObject("inner.ecore#//C"), Is.Not.Null);

            inner.UnLoad();

            Assert.Multiple(() =>
            {
                Assert.That(new[] { outer, middle, inner }.Any(x => x.IsLoaded() || x.AllContents().Any()), Is.False);
                Assert.That(referenced.IsLoaded(), Is.True);
                Assert.That(separate.IsLoaded(), Is.True);
            });

            var a = Class(outer.Load(null), "A");

            Assert.That(a.ESuperTypes.Single().ESuperTypes.Single().ESuperTypes.Single(), Is.SameAs(Class((EPackage)referenced.Contents.Single(), "D")));
        }

        [Test]
        public void Verify_that_a_resource_can_be_requested_on_demand_after_a_failed_load_and_after_it_is_unloaded()
        {
            var uri = this.CreateResource("model", UnresolvedReference).URI;

            Assert.That(() => this.resourceSet.Resource(uri, true), Throws.InvalidOperationException);

            this.CreateResource("model", Class("A"));

            Assert.That(this.resourceSet.Resource(uri, false)!.IsLoaded(), Is.False);

            var resource = this.resourceSet.Resource(uri, true)!;
            Assert.That(resource.IsLoaded(), Is.True);

            resource.UnLoad();
            Assert.That(this.resourceSet.Resource(uri, true)!.Contents, Has.Count.EqualTo(1));

            resource.UnLoad();
            File.Delete(uri.LocalPath);

            Assert.That(this.resourceSet.Resource(uri, true), Is.SameAs(resource));
            Assert.That(resource.IsLoaded(), Is.False);
        }

        [Test]
        public void Verify_that_content_that_was_added_without_loading_a_file_is_kept_when_the_resource_is_requested()
        {
            var resource = this.CreateResource("model", Class("A"));
            var package = new EPackage(resource) { Name = "added" };
            resource.Contents.Add(package);

            Assert.That(this.resourceSet.Resource(resource.URI, true)!.Contents.Single(), Is.SameAs(package));
        }

        [Test]
        public void Verify_that_a_resource_without_a_resource_set_can_be_loaded_again()
        {
            var uri = this.CreateResource("model", "<eClassifiers>").URI;
            var resource = new Resource { URI = uri };

            Assert.That(() => resource.Load(null), Throws.InstanceOf<XmlException>());
            Assert.That(resource.Errors.Count(), Is.EqualTo(1));

            this.CreateResource("model", Class("B") + Class("A", "#//B"));

            for (var count = 0; count < 2; count++)
            {
                var package = resource.Load(null);

                Assert.That(Class(package, "A").ESuperTypes.Single(), Is.SameAs(Class(package, "B")));
                Assert.That(resource.Errors, Is.Empty);

                resource.UnLoad();
                Assert.That(resource.AllContents(), Is.Empty);
            }
        }

        [Test]
        public void Verify_that_an_unloaded_resource_does_not_load_itself_when_an_element_is_requested()
        {
            var resource = this.CreateResource("model", Class("B"));
            resource.Load(null);
            resource.UnLoad();

            Assert.Multiple(() =>
            {
                Assert.That(resource.GetEObject("model.ecore#//B"), Is.Null);
                Assert.That(resource.IsLoaded(), Is.False);
                Assert.That(resource.Errors.Count(), Is.EqualTo(1));
            });
        }

        [Test]
        public void Verify_that_a_long_chain_of_files_throws_an_exception_and_can_be_loaded_with_a_larger_stack()
        {
            const int NumberOfFiles = 800;

            for (var index = 0; index < NumberOfFiles; index++)
            {
                this.CreateResource($"f{index}", Class("A", index == NumberOfFiles - 1 ? null : $"f{index + 1}.ecore#//A"));
            }

            var resources = this.resourceSet.Resources;

            Assert.That(
                () => RunOnThread(SmallStackInKilobytes, () => resources[0].Load(null)),
                Throws.InvalidOperationException.With.Message.Contains("files that refer to each other").And.Message.Contains("nested too deeply"));

            Assert.Multiple(() =>
            {
                Assert.That(resources.Any(x => x.IsLoaded() || x.AllContents().Any()), Is.False);
                Assert.That(resources.Count(x => x.Errors.Any()), Is.EqualTo(1));
            });

            RunOnThread(LargeStackInKilobytes, () => resources[0].Load(null));

            Assert.That(resources.All(x => x.IsLoaded()), Is.True);
        }

        [Test]
        public void Verify_that_a_long_chain_of_files_through_annotations_is_loaded_up_to_the_file_that_is_nested_too_deeply()
        {
            const int NumberOfFiles = 800;

            for (var index = 0; index < NumberOfFiles; index++)
            {
                var reference = $"<contents xsi:type=\"ecore:EReference\" name=\"r\" eType=\"f{index + 1}.ecore#//A\"/>";

                this.CreateResource($"f{index}", Class("A") + (index == NumberOfFiles - 1 ? string.Empty : $"<eAnnotations source=\"s\">{reference}{reference}</eAnnotations>"));
            }

            var resources = this.resourceSet.Resources;

            RunOnThread(SmallStackInKilobytes, () => resources[0].Load(null));

            var numberOfLoadedFiles = resources.TakeWhile(x => x.IsLoaded()).Count();

            Assert.Multiple(() =>
            {
                Assert.That(numberOfLoadedFiles, Is.InRange(1, NumberOfFiles - 1));
                Assert.That(resources.Skip(numberOfLoadedFiles).Any(x => x.IsLoaded()), Is.False);
                Assert.That(resources.Take(numberOfLoadedFiles - 1).SelectMany(x => x.Errors), Is.Empty);

                // both references to the file that could not be loaded
                Assert.That(resources[numberOfLoadedFiles - 1].Errors.Select(x => x.Message), Has.Exactly(2).Contains("nested too deeply"));
            });
        }

        [Test]
        public void Verify_that_files_that_can_not_be_loaded_and_refer_to_each_other_from_annotations_are_read_once([Values] bool isEachFileFailing)
        {
            const int NumberOfFiles = 8;

            var logger = new Mock<ILogger>();
            logger.Setup(x => x.IsEnabled(It.IsAny<LogLevel>())).Returns(true);
            var loggerFactory = new Mock<ILoggerFactory>();
            loggerFactory.Setup(x => x.CreateLogger(It.IsAny<string>())).Returns(logger.Object);
            this.resourceSet = new ResourceSet(loggerFactory.Object);

            for (var index = 0; index < NumberOfFiles; index++)
            {
                // either each file refers to all others, or only to the files after it
                var references = Enumerable.Range(0, NumberOfFiles)
                    .Where(x => isEachFileFailing ? x != index : x > index)
                    .Select(x => $"<contents xsi:type=\"ecore:EReference\" name=\"r{x}\" eType=\"f{x}.ecore#//A\"/>");

                var failure = isEachFileFailing || index > 0 ? UnresolvedReference : string.Empty;

                this.CreateResource($"f{index}", $"{Class("A")}<eAnnotations source=\"s\">{string.Concat(references)}</eAnnotations>{failure}");
            }

            var resource = this.resourceSet.Resources[0];

            if (isEachFileFailing)
            {
                Assert.That(() => resource.Load(null), Throws.InvalidOperationException);
            }
            else
            {
                resource.Load(null);
            }

            Assert.Multiple(() =>
            {
                Assert.That(logger.Invocations.Count(x => x.Arguments.Any(argument => argument?.ToString() == "start parsing Ecore file")), Is.EqualTo(NumberOfFiles));
                Assert.That(resource.IsLoaded(), Is.Not.EqualTo(isEachFileFailing));
                Assert.That(resource.Errors.Count(x => x.Message.Contains(".ecore#//A' could not be resolved")), Is.EqualTo(NumberOfFiles - 1));
                Assert.That(resource.Errors.Select(x => x.Message), Is.All.Contains("DoesNotExist"));

                // the cause is in the message once, and not once for each file
                Assert.That(resource.Errors.Select(x => x.Message.Split("could not be loaded").Length), Is.All.LessThanOrEqualTo(2));
                Assert.That(this.resourceSet.FailuresInCurrentLoad, Is.Empty);
            });
        }

        [Test]
        public void Verify_that_a_file_that_was_loaded_before_a_failed_load_stays_loaded()
        {
            var earlier = this.CreateResource("earlier", Class("E"));
            earlier.Load(null);

            var resource = this.CreateResource("model", Class("A", "earlier.ecore#//E") + UnresolvedReference);

            Assert.That(() => resource.Load(null), Throws.InvalidOperationException);
            Assert.That(earlier.IsLoaded(), Is.True);
        }

        [Test]
        public void Verify_that_a_created_resource_is_loaded_when_another_file_refers_to_it()
        {
            var inner = this.CreateResource("inner", Class("B"));
            var outer = this.CreateResource("outer", Class("A", "inner.ecore#//B"));

            var package = outer.Load(null);

            Assert.Multiple(() =>
            {
                Assert.That(inner.IsLoaded(), Is.True);
                Assert.That(Class(package, "A").ESuperTypes.Single(), Is.SameAs(Class(inner.Load(null), "B")));
            });
        }

        [Test]
        public void Verify_that_a_reference_to_a_created_resource_without_a_file_is_recorded_as_an_error()
        {
            var inner = this.CreateResource("inner", Class("B"));
            File.Delete(inner.URI.LocalPath);

            var outer = this.CreateResource("outer", Class("A", "inner.ecore#//B"));

            Assert.That(() => outer.Load(null), Throws.InvalidOperationException);
            Assert.That(outer.Errors.Single().Message, Does.Contain("could not be found"));
        }

        /// <summary>
        /// Writes a file with the supplied content in the root package and creates a resource for it.
        /// </summary>
        /// <param name="name">
        /// The name of the file and the root package.
        /// </param>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <returns>
        /// The <see cref="Resource"/>, that is not loaded.
        /// </returns>
        private Resource CreateResource(string name, string content)
        {
            var path = Path.Combine(this.directory.FullName, $"{name}.ecore");

            File.WriteAllText(
                path,
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\r\n" +
                "<ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
                $"xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" name=\"{name}\" nsURI=\"http://{name}\" nsPrefix=\"{name}\">\r\n" +
                content +
                "</ecore:EPackage>");

            return this.resourceSet.CreateResource(new Uri(path));
        }

        /// <summary>
        /// Creates the markup of a class.
        /// </summary>
        /// <param name="name">
        /// The name of the class.
        /// </param>
        /// <param name="superType">
        /// The reference to the super type, or null.
        /// </param>
        /// <returns>
        /// The markup.
        /// </returns>
        private static string Class(string name, string? superType = null)
        {
            return $"<eClassifiers xsi:type=\"ecore:EClass\" name=\"{name}\"{(superType == null ? string.Empty : $" eSuperTypes=\"{superType}\"")}/>";
        }

        /// <summary>
        /// Queries a class from a package.
        /// </summary>
        /// <param name="package">
        /// The <see cref="EPackage"/>.
        /// </param>
        /// <param name="name">
        /// The name of the class.
        /// </param>
        /// <returns>
        /// The <see cref="EClass"/>.
        /// </returns>
        private static EClass Class(EPackage package, string name)
        {
            return package.EClassifiers.OfType<EClass>().Single(x => x.Name == name);
        }

        /// <summary>
        /// Runs a function on a new thread with the supplied stack size.
        /// </summary>
        /// <typeparam name="T">
        /// The type of the result.
        /// </typeparam>
        /// <param name="stackSizeInKilobytes">
        /// The stack size.
        /// </param>
        /// <param name="function">
        /// The function to run.
        /// </param>
        /// <returns>
        /// The result of the function. An exception that it throws is thrown to the caller.
        /// </returns>
        private static T RunOnThread<T>(int stackSizeInKilobytes, Func<T> function)
        {
            T result = default!;
            ExceptionDispatchInfo? exception = null;

            var thread = new Thread(
                () =>
                {
                    try
                    {
                        result = function();
                    }
                    catch (Exception caughtException)
                    {
                        exception = ExceptionDispatchInfo.Capture(caughtException);
                    }
                },
                stackSizeInKilobytes * 1024);

            thread.Start();
            thread.Join();

            exception?.Throw();

            return result;
        }
    }
}
