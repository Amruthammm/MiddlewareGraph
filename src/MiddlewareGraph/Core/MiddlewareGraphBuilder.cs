using System.Text;
using MiddlewareGraph.Export;

namespace MiddlewareGraph.Core;

/// <summary>
/// Mutable builder that collects middleware descriptors during startup,
/// then freezes into an immutable IMiddlewareGraph.
/// </summary>
internal sealed class MiddlewareGraphBuilder : IMiddlewareGraph
{
    private readonly List<MiddlewareDescriptor> _descriptors = new();
    private volatile bool _frozen;
    private IReadOnlyList<MiddlewareDescriptor>? _flattenedCache;

    public IReadOnlyList<MiddlewareDescriptor> Pipeline => _descriptors.AsReadOnly();

    public IReadOnlyList<MiddlewareDescriptor> FlattenedPipeline
    {
        get
        {
            if (_flattenedCache is not null)
                return _flattenedCache;

            var flat = new List<MiddlewareDescriptor>();
            Flatten(_descriptors, flat);
            _flattenedCache = flat.AsReadOnly();
            return _flattenedCache;
        }
    }

    public int Count => FlattenedPipeline.Count;

    internal void Add(MiddlewareDescriptor descriptor)
    {
        if (_frozen)
            throw new InvalidOperationException(
                "Cannot add middleware after the pipeline has been frozen.");

        _descriptors.Add(descriptor);
        _flattenedCache = null;
    }

    internal void Freeze()
    {
        _frozen = true;
    }

    public IReadOnlyList<MiddlewareDescriptor> GetBranches()
    {
        return _descriptors.Where(d => d.IsBranch).ToList().AsReadOnly();
    }

    public IReadOnlyList<PipelineNode> GetPipelineTree()
    {
        return _descriptors.Select((d, i) => new PipelineNode
        {
            Descriptor = d,
            Depth = 0,
            Children = d.BranchChildren?.Select((c, j) => new PipelineNode
            {
                Descriptor = c,
                Depth = 1,
                Children = new List<PipelineNode>()
            }).ToList() ?? new List<PipelineNode>()
        }).ToList().AsReadOnly();
    }

    public MiddlewareDescriptor? Find<T>() where T : class
    {
        var typeName = typeof(T).FullName;
        return FlattenedPipeline.FirstOrDefault(d =>
            string.Equals(d.FullTypeName, typeName, StringComparison.Ordinal));
    }

    public MiddlewareDescriptor? Find(string typeName)
    {
        return FlattenedPipeline.FirstOrDefault(d =>
            d.DisplayName.Contains(typeName, StringComparison.OrdinalIgnoreCase) ||
            (d.FullTypeName?.Contains(typeName, StringComparison.OrdinalIgnoreCase) ?? false));
    }

    public bool IsBefore<TBefore, TAfter>() where TBefore : class where TAfter : class
    {
        var before = Find<TBefore>();
        var after = Find<TAfter>();

        if (before is null || after is null)
            return false;

        return before.Order < after.Order;
    }

    public string ExportMermaid()
    {
        return MermaidExporter.Export(Pipeline);
    }

    public string ExportPlantUml()
    {
        return PlantUmlExporter.Export(Pipeline);
    }

    private static void Flatten(IReadOnlyList<MiddlewareDescriptor> descriptors, List<MiddlewareDescriptor> result)
    {
        foreach (var d in descriptors)
        {
            result.Add(d);
            if (d.BranchChildren is not null)
                Flatten(d.BranchChildren, result);
        }
    }
}
