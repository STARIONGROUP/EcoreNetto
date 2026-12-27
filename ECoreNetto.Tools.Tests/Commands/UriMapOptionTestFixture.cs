// ------------------------------------------------------------------------------------------------
// <copyright file="UriMapOptionTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2017-2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace ECoreNetto.Tools.Tests.Commands
{
    using System;
    using System.Collections.Generic;
    using System.CommandLine;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    using ECoreNetto.Reporting.Generators;
    using ECoreNetto.Tools.Commands;
    using ECoreNetto.Tools.Services;

    using Moq;

    using NUnit.Framework;

    /// <summary>
    /// Suite of tests for the <c>--uri-map</c> option of the <see cref="ReportCommand"/>.
    /// </summary>
    [TestFixture]
    public class UriMapOptionTestFixture
    {
        private Dictionary<Uri, Uri> uriMap = null!;

        private Mock<IHtmlReportGenerator> htmlReportGenerator = null!;

        private DirectoryInfo directory = null!;

        [SetUp]
        public void SetUp()
        {
            this.directory = Directory.CreateDirectory(Path.Combine(TestContext.CurrentContext.TestDirectory, $"{Guid.NewGuid():N}"));
            this.uriMap = new Dictionary<Uri, Uri>();
            this.htmlReportGenerator = new Mock<IHtmlReportGenerator>();
            this.htmlReportGenerator.Setup(x => x.UriMap).Returns(this.uriMap);
            this.htmlReportGenerator.Setup(x => x.IsValidReportExtension(It.IsAny<FileInfo>())).Returns(Tuple.Create(true, "valid extension"));
        }

        [TearDown]
        public void TearDown()
        {
            this.directory.Delete(true);
        }

        [Test]
        public async Task Verify_that_the_mappings_are_added_to_the_generator()
        {
            var folder = this.directory.CreateSubdirectory("a=b [c]").FullName;
            var file = this.WriteFile("base.ecore", string.Empty);

            var result = await this.InvokeAsync("--uri-map", $"platform:/plugin/={folder}", "-m", $"http://www.example.org/base={Path.GetRelativePath(Environment.CurrentDirectory, file)}");

            Assert.Multiple(() =>
            {
                Assert.That(result, Is.EqualTo(0));
                Assert.That(this.uriMap, Has.Count.EqualTo(2));
                Assert.That(this.uriMap[new Uri("platform:/plugin/")].LocalPath, Is.EqualTo(folder));
                Assert.That(this.uriMap[new Uri("http://www.example.org/base")].LocalPath, Is.EqualTo(file));
            });

            this.htmlReportGenerator.Verify(x => x.GenerateReport(It.IsAny<FileInfo>(), It.IsAny<FileInfo>()), Times.Once);
        }

        [TestCase("platform:/plugin/")]
        [TestCase("platform:/plugin/=")]
        [TestCase("=.")]
        [TestCase("plugin/org.a=.")]
        [TestCase("file:///plugin/org.a=.")]
        [TestCase("platform:/plugin/=does-not-exist [red]")]
        [TestCase("platform:/plugin/=.", "platform:/plugin=.")]
        public async Task Verify_that_an_invalid_mapping_returns_not_0(params string[] mappings)
        {
            var result = await this.InvokeAsync(mappings.SelectMany(x => new[] { "--uri-map", x }).ToArray());

            Assert.That(result, Is.EqualTo(-1));

            this.htmlReportGenerator.Verify(x => x.GenerateReport(It.IsAny<FileInfo>(), It.IsAny<FileInfo>()), Times.Never);
        }

        [Test]
        public async Task Verify_that_the_console_app_uses_the_mappings()
        {
            var folder = Path.GetDirectoryName(this.WriteFile("base/base.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"Base\"/>"));
            var input = this.WriteFile("main.ecore", "<eClassifiers xsi:type=\"ecore:EClass\" name=\"C\" eSuperTypes=\"platform:/plugin/org.a/base.ecore#//Base\"/>");
            var output = Path.Combine(this.directory.FullName, "report.html");

            var args = new[] { "html-report", "--no-logo", "--input-model", input, "--output-report", output };

            var exitCode = await Program.Main(args);
            var exitCodeWithMapping = await Program.Main(args.Append("-m").Append($"platform:/plugin/org.a/={folder}").ToArray());

            Assert.Multiple(() =>
            {
                Assert.That(exitCode, Is.EqualTo(-1));
                Assert.That(exitCodeWithMapping, Is.EqualTo(0));
                Assert.That(File.Exists(output), Is.True);
            });
        }

        /// <summary>
        /// Invokes the html-report command with the supplied options.
        /// </summary>
        /// <param name="options">
        /// The options that are added to the command.
        /// </param>
        /// <returns>
        /// The exit code.
        /// </returns>
        private async Task<int> InvokeAsync(params string[] options)
        {
            var rootCommand = new RootCommand { new HtmlReportCommand() };
            var handler = new HtmlReportCommand.Handler(this.htmlReportGenerator.Object, Mock.Of<IVersionChecker>()) { StatusDelay = TimeSpan.Zero };

            var args = new[] { "html-report", "--no-logo", "--input-model", this.WriteFile("main.ecore", string.Empty), "--output-report", "report.html" };

            return await handler.InvokeAsync(rootCommand.Parse(args.Concat(options).ToArray()), CancellationToken.None);
        }

        /// <summary>
        /// Writes a file with the supplied content in the root package.
        /// </summary>
        /// <param name="path">
        /// The path of the file, relative to the folder of the test.
        /// </param>
        /// <param name="content">
        /// The markup of the content of the root package.
        /// </param>
        /// <returns>
        /// The full path of the file.
        /// </returns>
        private string WriteFile(string path, string content)
        {
            var file = new FileInfo(Path.Combine(this.directory.FullName, path));
            file.Directory!.Create();

            File.WriteAllText(
                file.FullName,
                "<?xml version=\"1.0\" encoding=\"UTF-8\"?><ecore:EPackage xmi:version=\"2.0\" xmlns:xmi=\"http://www.omg.org/XMI\" " +
                "xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:ecore=\"http://www.eclipse.org/emf/2002/Ecore\" " +
                $"name=\"p\" nsURI=\"p\" nsPrefix=\"p\">{content}</ecore:EPackage>");

            return file.FullName;
        }
    }
}
