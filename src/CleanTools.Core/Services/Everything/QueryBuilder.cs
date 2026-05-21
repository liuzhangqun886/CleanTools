using CleanTools.SDK.Abstractions;

namespace CleanTools.Core.Services.Everything;

/// <summary>
/// Everything 查询构建器实现
/// </summary>
public class QueryBuilder : IQueryBuilder
{
    private readonly IEverythingService _everythingService;
    private readonly List<string> _conditions = new();

    public QueryBuilder(IEverythingService everythingService)
    {
        _everythingService = everythingService ?? throw new ArgumentNullException(nameof(everythingService));
    }

    public IQueryBuilder Path(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, nameof(path));
        _conditions.Add($"path:\"{path}\"");
        return this;
    }

    public IQueryBuilder Extension(string extension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(extension, nameof(extension));
        _conditions.Add($"*.{extension.TrimStart('.')}");
        return this;
    }

    public IQueryBuilder Size(long minSize, long? maxSize = null)
    {
        var condition = maxSize.HasValue
            ? $"size:{minSize}-{maxSize.Value}"
            : $"size:>{minSize}";
        _conditions.Add(condition);
        return this;
    }

    public IQueryBuilder Date(DateTime from, DateTime? to = null)
    {
        var toDate = to ?? DateTime.Now;
        _conditions.Add($"dm:{from:yyyy-MM-dd}..{toDate:yyyy-MM-dd}");
        return this;
    }

    public IQueryBuilder Where(string condition)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(condition, nameof(condition));
        _conditions.Add(condition);
        return this;
    }

    public string Build()
    {
        return string.Join(" ", _conditions);
    }

    public async Task<IEnumerable<SearchResult>> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var query = Build();
        return await _everythingService.SearchAsync(query, cancellationToken);
    }
}
