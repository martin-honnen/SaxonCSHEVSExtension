using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.Extensibility;
using Saxon.Api;
using System.Reflection;
using System.Runtime.Loader;

namespace SaxonCSHEVSExtension
{
    /// <summary>
    /// Extension entrypoint for the VisualStudio.Extensibility extension.
    /// </summary>
    [VisualStudioContribution]
    internal class ExtensionEntrypoint : Extension
    {

        private static readonly string ExtensionDirectory =
            Path.GetDirectoryName(typeof(ExtensionEntrypoint).Assembly.Location)!;

        // Der Load Context der Extension selbst
        private static readonly AssemblyLoadContext ExtensionLoadContext =
            AssemblyLoadContext.GetLoadContext(typeof(ExtensionEntrypoint).Assembly)!;

        public ExtensionEntrypoint()
        {
            AppDomain.CurrentDomain.AssemblyResolve += OnAssemblyResolve;
        }

        private static Assembly? OnAssemblyResolve(object? sender, ResolveEventArgs args)
        {
            var assemblyName = new AssemblyName(args.Name);

            // Bereits im gleichen Load Context geladene Assembly zurückgeben
            var alreadyLoaded = ExtensionLoadContext.Assemblies
                .FirstOrDefault(a => string.Equals(
                    a.GetName().Name,
                    assemblyName.Name,
                    StringComparison.OrdinalIgnoreCase));

            if (alreadyLoaded != null)
                return alreadyLoaded;

            // Aus dem Extension-Verzeichnis in den richtigen Load Context laden
            var path = Path.Combine(ExtensionDirectory, assemblyName.Name + ".dll");
            return File.Exists(path) ? ExtensionLoadContext.LoadFromAssemblyPath(path) : null;
        }
        /// <inheritdoc/>
        public override ExtensionConfiguration ExtensionConfiguration => new()
        {
            Metadata = new(
                    id: "SaxonCSHEVSExtension.96645057-06d1-4616-a845-59546c688109",
                    version: this.ExtensionAssemblyVersion,
                    publisherName: "Liberty Development",
                    displayName: "SaxonCS-HE VS Extension for XSLT 3.0",
                    description: "XSLT 3.0 using SaxonCS-HE"),
        };

        /// <inheritdoc />
        protected override void InitializeServices(IServiceCollection serviceCollection)
        {
            base.InitializeServices(serviceCollection);

            // You can configure dependency injection here by adding services to the serviceCollection.
            serviceCollection.AddSingleton<Processor>(new Processor());
            serviceCollection.AddScoped<SaxonCSHEOutputService>();
        }
    }
}
