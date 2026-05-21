using CleanTools.Core.Services.Everything;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;

namespace CleanTools.Core.Tests;

/// <summary>
/// Everything 服务测试
/// </summary>
[TestClass]
public class EverythingServiceTests
{
    private ILogger<EverythingService> _logger = null!;
    private ILogger<EverythingChecker> _checkerLogger = null!;
    private EverythingChecker _checker = null!;
    private EverythingService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        var loggerMock = new Mock<ILogger<EverythingService>>();
        _logger = loggerMock.Object;

        var checkerLoggerMock = new Mock<ILogger<EverythingChecker>>();
        _checkerLogger = checkerLoggerMock.Object;

        _checker = new EverythingChecker(_checkerLogger);
        _service = new EverythingService(_logger, _checker);
    }

    [TestMethod]
    public void IsRunning_ShouldReturnBooleanValue()
    {
        // Act
        var isRunning = _service.IsRunning();

        // Assert
        // 结果取决于 Everything 是否正在运行
        Assert.IsNotNull(isRunning);
    }

    [TestMethod]
    public async Task SearchAsync_WithValidQuery_ShouldReturnResults()
    {
        // Arrange
        var query = "*.dll";

        try
        {
            // Act
            var results = await _service.SearchAsync(query);

            // Assert
            Assert.IsNotNull(results);
            // 如果 Everything 正在运行，应该能找到结果
        }
        catch (InvalidOperationException ex)
        {
            // Everything 未运行时会抛出异常，这是预期行为
            Assert.IsTrue(ex.Message.Contains("Everything 未就绪"));
        }
    }

    [TestMethod]
    public async Task SearchByExtensionAsync_ShouldReturnResults()
    {
        // Arrange
        var extension = "dll";

        try
        {
            // Act
            var results = await _service.SearchByExtensionAsync(extension);

            // Assert
            Assert.IsNotNull(results);
        }
        catch (InvalidOperationException ex)
        {
            // Everything 未运行时会抛出异常，这是预期行为
            Assert.IsTrue(ex.Message.Contains("Everything 未就绪"));
        }
    }

    [TestMethod]
    public void CreateQuery_ShouldReturnQueryBuilder()
    {
        // Act
        var builder = _service.CreateQuery();

        // Assert
        Assert.IsNotNull(builder);
    }

    [TestMethod]
    public void GetStatus_ShouldReturnStatus()
    {
        // Act
        var status = _service.GetStatus();

        // Assert
        Assert.IsNotNull(status);
        Assert.IsNotNull(status.GetStatusDescription());
        Assert.IsNotNull(status.GetSuggestedAction());
    }
}
