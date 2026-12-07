using InputBox.Core.Configuration;
using System.Reflection;
using System.Text.Json;
using Xunit;

namespace InputBox.Tests;

/// <summary>
/// AppSettings 關鍵常數驗證、屬性夾緊與 GamepadConfigSnapshot 快照邏輯測試
/// <para>確保影響安全、A11y 與行為邊界的常數及夾緊規則不會因重構而意外改變。</para>
/// </summary>
[Collection(AppSettingsTestRequirements.CollectionName)]
public sealed class AppSettingsTests : IDisposable
{
    /// <summary>
    /// 測試期間使用的設定檔路徑。
    /// </summary>
    private static readonly string ConfigPath = Path.Combine(
        AppSettings.ConfigDirectory, "appsettings.json");

    /// <summary>
    /// 備份原始設定檔的暫存路徑，用於測試結束後還原使用者資料。
    /// </summary>
    private static readonly string BackupPath = ConfigPath + ".testbackup";

    /// <summary>
    /// 測試開始前的快速鍵設定，供測試後還原記憶體內狀態。
    /// </summary>
    private readonly string _originalHotKeyKey = AppSettings.Current.HotKeyKey;

    /// <summary>
    /// 測試開始前的遊戲控制器輸入 API 設定，供測試後還原記憶體內狀態。
    /// </summary>
    private readonly AppSettings.GamepadProvider _originalGamepadProvider = AppSettings.Current.GamepadProviderType;

    /// <summary>
    /// 測試開始前的歷程容量設定，供測試後還原記憶體內狀態。
    /// </summary>
    private readonly int _originalHistoryCapacity = AppSettings.Current.HistoryCapacity;

    /// <summary>
    /// 建構子：若設定檔存在則先備份，確保測試不污染使用者原始資料。
    /// </summary>
    public AppSettingsTests()
    {
        Directory.CreateDirectory(AppSettings.ConfigDirectory);

        if (File.Exists(ConfigPath))
        {
            File.Copy(ConfigPath, BackupPath, overwrite: true);
        }
    }

    /// <summary>
    /// 還原測試期間的設定檔變更，並清除殘留的暫存檔。
    /// </summary>
    public void Dispose()
    {
        AppSettings.Current.HotKeyKey = _originalHotKeyKey;
        AppSettings.Current.GamepadProviderType = _originalGamepadProvider;
        AppSettings.Current.HistoryCapacity = _originalHistoryCapacity;

        foreach (string tempFile in Directory.GetFiles(AppSettings.ConfigDirectory, "appsettings.json*.tmp"))
        {
            File.Delete(tempFile);
        }

        if (File.Exists(BackupPath))
        {
            File.Move(BackupPath, ConfigPath, overwrite: true);
        }
        else if (File.Exists(ConfigPath))
        {
            File.Delete(ConfigPath);
        }
    }

    // ── 整數屬性夾緊 ────────────────────────────────────────────────────────

    /// <summary>
    /// WindowRestoreDelay 低於下限 0 時應夾緊至 0。
    /// </summary>
    [Fact]
    public void WindowRestoreDelay_BelowMin_ClampsToZero()
    {
        var settings = new AppSettings { WindowRestoreDelay = -1 };
        Assert.Equal(0, settings.WindowRestoreDelay);
    }

    /// <summary>
    /// WindowRestoreDelay 超過上限 5000 時應夾緊至 5000。
    /// </summary>
    [Fact]
    public void WindowRestoreDelay_AboveMax_ClampsTo5000()
    {
        var settings = new AppSettings { WindowRestoreDelay = 99999 };
        Assert.Equal(5000, settings.WindowRestoreDelay);
    }

    /// <summary>
    /// HistoryCapacity 最小值為 1（不允許 0）。
    /// </summary>
    [Fact]
    public void HistoryCapacity_Zero_ClampsToOne()
    {
        var settings = new AppSettings { HistoryCapacity = 0 };
        Assert.Equal(1, settings.HistoryCapacity);
    }

    /// <summary>
    /// HistoryCapacity 上限為 1000。
    /// </summary>
    [Fact]
    public void HistoryCapacity_AboveMax_ClampsTo1000()
    {
        var settings = new AppSettings { HistoryCapacity = 5000 };
        Assert.Equal(1000, settings.HistoryCapacity);
    }

    /// <summary>
    /// ClipboardRetryDelay 下限為 0，上限為 1000。
    /// </summary>
    [Theory]
    [InlineData(-10, 0)]
    [InlineData(0, 0)]
    [InlineData(500, 500)]
    [InlineData(1000, 1000)]
    [InlineData(9999, 1000)]
    public void ClipboardRetryDelay_ClampsCorrectly(int input, int expected)
    {
        var settings = new AppSettings { ClipboardRetryDelay = input };
        Assert.Equal(expected, settings.ClipboardRetryDelay);
    }

    /// <summary>
    /// TouchKeyboardDismissDelay 下限為 0，上限為 5000。
    /// </summary>
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(300, 300)]
    [InlineData(5001, 5000)]
    public void TouchKeyboardDismissDelay_ClampsCorrectly(int input, int expected)
    {
        var settings = new AppSettings { TouchKeyboardDismissDelay = input };
        Assert.Equal(expected, settings.TouchKeyboardDismissDelay);
    }

    // ── 浮點屬性夾緊 ────────────────────────────────────────────────────────

    /// <summary>
    /// WindowOpacity 低於 0.1f 時應夾緊至 0.1f（防止視窗完全隱形）。
    /// </summary>
    [Fact]
    public void WindowOpacity_BelowMin_ClampsTo01()
    {
        var settings = new AppSettings { WindowOpacity = 0.0f };
        Assert.Equal(0.1f, settings.WindowOpacity, precision: 5);
    }

    /// <summary>
    /// WindowOpacity 超過 1.0f 時應夾緊至 1.0f。
    /// </summary>
    [Fact]
    public void WindowOpacity_AboveMax_ClampsTo10()
    {
        var settings = new AppSettings { WindowOpacity = 1.5f };
        Assert.Equal(1.0f, settings.WindowOpacity, precision: 5);
    }

    /// <summary>
    /// VibrationIntensity 下限為 0.0f，上限為 1.0f。
    /// </summary>
    [Theory]
    [InlineData(-0.1f, 0.0f)]
    [InlineData(0.5f, 0.5f)]
    [InlineData(1.1f, 1.0f)]
    public void VibrationIntensity_ClampsCorrectly(float input, float expected)
    {
        var settings = new AppSettings { VibrationIntensity = input };
        Assert.Equal(expected, settings.VibrationIntensity, precision: 5);
    }

    // ── HotKeyKey null 守衛 ──────────────────────────────────────────────────

    /// <summary>
    /// HotKeyKey 設為 null 時應回退至預設值 "I"。
    /// </summary>
    [Fact]
    public void HotKeyKey_SetNull_FallsBackToDefaultI()
    {
        var settings = new AppSettings { HotKeyKey = null! };
        Assert.Equal("I", settings.HotKeyKey);
    }

    /// <summary>
    /// HotKeyKey 設為有效字串時應儲存原值。
    /// </summary>
    [Fact]
    public void HotKeyKey_ValidString_StoredAsIs()
    {
        var settings = new AppSettings { HotKeyKey = "F12" };
        Assert.Equal("F12", settings.HotKeyKey);
    }

    // ── GamepadConfigSnapshot 死區遲滯計算 ─────────────────────────────────

    /// <summary>
    /// 設定 ThumbDeadzoneEnter 後，快照中 ThumbDeadzoneEnter 應同步更新。
    /// </summary>
    [Fact]
    public void ThumbDeadzoneEnter_Set_SnapshotReflectsNewValue()
    {
        var settings = new AppSettings { ThumbDeadzoneEnter = 12000 };
        Assert.Equal(12000, settings.GamepadSettings.ThumbDeadzoneEnter);
    }

    /// <summary>
    /// Exit 閾值過高（超過 Enter - margin）時應自動下調，以確保遲滯緩衝空間。
    /// <para>Enter=10000, margin=Max(2000,3000)=3000 → Exit 上限為 7000。</para>
    /// </summary>
    [Fact]
    public void ThumbDeadzoneExit_TooHigh_IsAdjustedByHysteresis()
    {
        var settings = new AppSettings
        {
            ThumbDeadzoneEnter = 10000,
            ThumbDeadzoneExit = 9000  // 9000 > 7000 → 下調至 7000
        };
        Assert.Equal(7000, settings.GamepadSettings.ThumbDeadzoneExit);
    }

    /// <summary>
    /// Exit 閾值在緩衝空間內（低於 Enter - margin）時應保留原值。
    /// </summary>
    [Fact]
    public void ThumbDeadzoneExit_WithinHysteresis_KeptAsIs()
    {
        var settings = new AppSettings
        {
            ThumbDeadzoneEnter = 10000,
            ThumbDeadzoneExit = 5000  // 5000 < 7000 → 維持
        };
        Assert.Equal(5000, settings.GamepadSettings.ThumbDeadzoneExit);
    }

    /// <summary>
    /// Enter 值較小時，margin 使用最小值 2000，Exit 仍被正確下調。
    /// <para>Enter=3000, margin=Max(2000,900)=2000 → Exit 上限為 1000。</para>
    /// </summary>
    [Fact]
    public void ThumbDeadzoneExit_SmallEnter_UsesMinimumMargin()
    {
        var settings = new AppSettings
        {
            ThumbDeadzoneEnter = 3000,
            ThumbDeadzoneExit = 2500  // 2500 > 1000 → 下調至 1000
        };
        Assert.Equal(1000, settings.GamepadSettings.ThumbDeadzoneExit);
    }

    /// <summary>
    /// 使用者先調整 Exit，再降低 Enter 時，快照應重新夾緊 Exit 以維持遲滯安全區間。
    /// </summary>
    [Fact]
    public void ThumbDeadzoneEnter_LoweredAfterExitWasSet_ReclampsExit()
    {
        var settings = new AppSettings
        {
            ThumbDeadzoneEnter = 12000,
            ThumbDeadzoneExit = 8000
        };

        Assert.Equal(8000, settings.GamepadSettings.ThumbDeadzoneExit);

        settings.ThumbDeadzoneEnter = 6000;

        Assert.Equal(4000, settings.GamepadSettings.ThumbDeadzoneExit);
    }

    /// <summary>
    /// 模擬使用者在右鍵選單依序調整遊戲控制器數值時，快照應維持一致且保留所有設定。
    /// </summary>
    [Fact]
    public void GamepadSettings_SequentialMenuStyleUpdates_KeepSnapshotConsistent()
    {
        var settings = new AppSettings
        {
            ThumbDeadzoneEnter = 11000,
            ThumbDeadzoneExit = 7000,
            RepeatInitialDelayFrames = 45,
            RepeatIntervalFrames = 6
        };

        AppSettings.GamepadConfigSnapshot snapshot = settings.GamepadSettings;

        Assert.Equal(11000, snapshot.ThumbDeadzoneEnter);
        Assert.Equal(7000, snapshot.ThumbDeadzoneExit);
        Assert.Equal(45, snapshot.RepeatInitialDelayFrames);
        Assert.Equal(6, snapshot.RepeatIntervalFrames);
    }

    /// <summary>
    /// RepeatInitialDelayFrames 下限為 1，上限為 300，快照同步更新。
    /// </summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(30, 30)]
    [InlineData(999, 300)]
    public void RepeatInitialDelayFrames_ClampsAndUpdatesSnapshot(int input, int expected)
    {
        var settings = new AppSettings { RepeatInitialDelayFrames = input };
        Assert.Equal(expected, settings.GamepadSettings.RepeatInitialDelayFrames);
    }

    /// <summary>
    /// RepeatIntervalFrames 下限為 1，上限為 100，快照同步更新。
    /// </summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(5, 5)]
    [InlineData(200, 100)]
    public void RepeatIntervalFrames_ClampsAndUpdatesSnapshot(int input, int expected)
    {
        var settings = new AppSettings { RepeatIntervalFrames = input };
        Assert.Equal(expected, settings.GamepadSettings.RepeatIntervalFrames);
    }

    // ── GamepadConfigSnapshot record ────────────────────────────────────────

    /// <summary>
    /// GamepadConfigSnapshot record 各屬性應如實反映建構時傳入的值。
    /// </summary>
    [Fact]
    public void GamepadConfigSnapshot_Properties_MatchConstructorArgs()
    {
        var snapshot = new AppSettings.GamepadConfigSnapshot(7849, 2500, 30, 5);
        Assert.Equal(7849, snapshot.ThumbDeadzoneEnter);
        Assert.Equal(2500, snapshot.ThumbDeadzoneExit);
        Assert.Equal(30, snapshot.RepeatInitialDelayFrames);
        Assert.Equal(5, snapshot.RepeatIntervalFrames);
    }

    // ── WindowSwitchBufferBase 夾緊 ─────────────────────────────────────────

    /// <summary>
    /// WindowSwitchBufferBase 下限為 0，上限為 5000。
    /// </summary>
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(150, 150)]
    [InlineData(9999, 5000)]
    public void WindowSwitchBufferBase_ClampsCorrectly(int input, int expected)
    {
        var settings = new AppSettings { WindowSwitchBufferBase = input };
        Assert.Equal(expected, settings.WindowSwitchBufferBase);
    }

    // ── ThumbDeadzoneEnter 夾緊 ──────────────────────────────────────────────

    /// <summary>
    /// ThumbDeadzoneEnter 下限為 0，上限為 30000。
    /// </summary>
    [Theory]
    [InlineData(-1, 0)]
    [InlineData(7849, 7849)]
    [InlineData(30001, 30000)]
    public void ThumbDeadzoneEnter_ClampsToRange(int input, int expected)
    {
        var settings = new AppSettings { ThumbDeadzoneEnter = input };
        Assert.Equal(expected, settings.GamepadSettings.ThumbDeadzoneEnter);
    }

    // ── 預設值驗證 ──────────────────────────────────────────────────────────

    /// <summary>
    /// 新建 AppSettings 實例時，關鍵屬性應符合設計預設值。
    /// </summary>
    [Fact]
    public void NewInstance_HasExpectedDefaults()
    {
        var settings = new AppSettings();
        Assert.Equal(50, settings.WindowRestoreDelay);
        Assert.Equal(20, settings.ClipboardRetryDelay);
        Assert.Equal(300, settings.TouchKeyboardDismissDelay);
        Assert.Equal(150, settings.WindowSwitchBufferBase);
        Assert.Equal(100, settings.HistoryCapacity);
        Assert.Equal(1.0f, settings.WindowOpacity, precision: 5);
        Assert.Equal(0.7f, settings.VibrationIntensity, precision: 5);
        Assert.Equal("I", settings.HotKeyKey);
        Assert.True(settings.A11yInterruptEnabled);
        Assert.False(settings.EnableAnimatedVisualAlerts);
    }

    /// <summary>
    /// 新建 AppSettings 實例時，GamepadConfigSnapshot 預設值應一致。
    /// </summary>
    [Fact]
    public void NewInstance_GamepadSnapshotHasExpectedDefaults()
    {
        var settings = new AppSettings();
        Assert.Equal(7849, settings.GamepadSettings.ThumbDeadzoneEnter);
        Assert.Equal(30, settings.GamepadSettings.RepeatInitialDelayFrames);
        Assert.Equal(5, settings.GamepadSettings.RepeatIntervalFrames);
    }

    /// <summary>
    /// 實際儲存後重新載入時，需重啟相關設定應能從設定檔正確讀回，避免只驗證記憶體狀態而漏掉持久化回歸。
    /// </summary>
    [Fact]
    public void Save_ThenLoad_PersistsRestartRelatedSettings()
    {
        AppSettings.Current.HotKeyKey = "F9";
        AppSettings.Current.GamepadProviderType = AppSettings.GamepadProvider.GameInput;
        AppSettings.Current.HistoryCapacity = 321;

        AppSettings.Save();

        AppSettings.Current.HotKeyKey = "F1";
        AppSettings.Current.GamepadProviderType = AppSettings.GamepadProvider.XInput;
        AppSettings.Current.HistoryCapacity = 100;

        AppSettings.Load();

        Assert.Equal("F9", AppSettings.Current.HotKeyKey);
        Assert.Equal(AppSettings.GamepadProvider.GameInput, AppSettings.Current.GamepadProviderType);
        Assert.Equal(321, AppSettings.Current.HistoryCapacity);

        string json = File.ReadAllText(ConfigPath);
        Assert.Contains("\"HotKeyKey\": \"F9\"", json, StringComparison.Ordinal);
        Assert.Contains("\"HistoryCapacity\": 321", json, StringComparison.Ordinal);
        Assert.Contains("\"GamepadProviderType\": \"GameInput\"", json, StringComparison.Ordinal);
    }

    /// <summary>
    /// 併發寫入設定檔時，應保留有效 JSON，且不殘留任何暫存檔。
    /// </summary>
    [Fact]
    public async Task WriteConfigToFile_ConcurrentWrites_LeavesValidJsonAndNoTempFiles()
    {
        MethodInfo writeMethod = typeof(AppSettings).GetMethod(
            "WriteConfigToFile",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("找不到 WriteConfigToFile 方法。");

        Task[] tasks = [..
            Enumerable.Range(0, 8)
                .Select(i => Task.Run(
                    () => writeMethod.Invoke(null, [$"{{\"HotKeyKey\":\"F{i}\"}}"]),
                    TestContext.Current.CancellationToken))];

        await Task.WhenAll(tasks);

        Assert.True(File.Exists(ConfigPath));

        string json = await File.ReadAllTextAsync(ConfigPath, TestContext.Current.CancellationToken);
        using JsonDocument _ = JsonDocument.Parse(json);

        string[] tempFiles = Directory.GetFiles(AppSettings.ConfigDirectory, "appsettings.json*.tmp");
        Assert.Empty(tempFiles);
    }

    /// <summary>
    /// 目標設定檔已存在時，連續多輪併發呼叫 WriteConfigToFile 應保留有效 JSON，且每輪結束後皆不殘留暫存檔。
    /// </summary>
    [Fact]
    public async Task WriteConfigToFile_RepeatedConcurrentWritesWhenConfigExists_LeavesValidJsonAndNoTempFiles()
    {
        MethodInfo writeMethod = typeof(AppSettings).GetMethod(
            "WriteConfigToFile",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("找不到 WriteConfigToFile 方法。");

        await File.WriteAllTextAsync(
            ConfigPath,
            "{\"HotKeyKey\":\"I\"}",
            System.Text.Encoding.UTF8,
            TestContext.Current.CancellationToken);

        for (int round = 0; round < 5; round++)
        {
            Task[] tasks = [..
                Enumerable.Range(0, 8)
                    .Select(i => Task.Run(
                        () => writeMethod.Invoke(null, [$"{{\"HotKeyKey\":\"F{((round + i) % 12) + 1}\"}}"]),
                        TestContext.Current.CancellationToken))];

            await Task.WhenAll(tasks);

            Assert.True(File.Exists(ConfigPath));

            string json = await File.ReadAllTextAsync(ConfigPath, TestContext.Current.CancellationToken);
            using JsonDocument _ = JsonDocument.Parse(json);

            string[] tempFiles = Directory.GetFiles(AppSettings.ConfigDirectory, "appsettings.json*.tmp");
            Assert.Empty(tempFiles);
        }
    }

    /// <summary>
    /// 當設定檔被外部程序獨占鎖定導致替換失敗時，WriteConfigToFile 應安全捕捉例外並清除本次建立的暫存檔。
    /// </summary>
    [Fact]
    public void WriteConfigToFile_WhenTargetLocked_FailsGracefullyAndDeletesTempFile()
    {
        MethodInfo writeMethod = typeof(AppSettings).GetMethod(
            "WriteConfigToFile",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("找不到 WriteConfigToFile 方法。");

        File.WriteAllText(ConfigPath, "{\"HotKeyKey\":\"I\"}", System.Text.Encoding.UTF8);

        using FileStream lockedStream = new(
            ConfigPath,
            FileMode.Open,
            FileAccess.ReadWrite,
            FileShare.None);

        Exception? invocationException = Record.Exception(
            () => writeMethod.Invoke(null, ["{\"HotKeyKey\":\"F12\"}"]));

        Assert.Null(invocationException);

        string[] tempFiles = Directory.GetFiles(AppSettings.ConfigDirectory, "appsettings.json*.tmp");
        Assert.Empty(tempFiles);
    }

    /// <summary>
    /// 其他尚在進行中的新鮮暫存檔不應被目前這次儲存流程誤刪，避免併發寫入時後續 Move/Replace 因找不到檔案而失敗。
    /// </summary>
    [Fact]
    public void Save_WithFreshSiblingTempFile_PreservesPendingConcurrentWrite()
    {
        string pendingTempPath = Path.Combine(AppSettings.ConfigDirectory, $"appsettings.json.pending-{Guid.NewGuid():N}.tmp");
        File.WriteAllText(pendingTempPath, "pending-temp", System.Text.Encoding.UTF8);

        try
        {
            AppSettings.Current.HotKeyKey = "F11";
            AppSettings.Save();

            Assert.True(File.Exists(pendingTempPath));
        }
        finally
        {
            if (File.Exists(pendingTempPath))
            {
                File.Delete(pendingTempPath);
            }
        }
    }

    /// <summary>
    /// 符合本服務 GUID 命名格式的殘留暫存檔應在下次成功儲存後被清理，避免設定目錄長期累積垃圾檔案。
    /// </summary>
    [Fact]
    public void Save_WithStaleManagedTempFile_CleansUpOrphanedTempFiles()
    {
        string staleTempPath = Path.Combine(AppSettings.ConfigDirectory, $"appsettings.json.{Guid.NewGuid():N}.tmp");
        File.WriteAllText(staleTempPath, "stale-temp", System.Text.Encoding.UTF8);
        File.SetLastWriteTimeUtc(staleTempPath, DateTime.UtcNow.AddMinutes(-10));

        AppSettings.Current.HotKeyKey = "F10";
        AppSettings.Save();

        string[] tempFiles = Directory.GetFiles(AppSettings.ConfigDirectory, "appsettings.json*.tmp");
        Assert.Empty(tempFiles);
    }

    /// <summary>
    /// 不屬於本服務 GUID 命名格式的舊暫存檔不應被清理流程刪除，避免誤刪其他流程的檔案。
    /// </summary>
    [Fact]
    public void Save_WithStaleUnmanagedTempFile_PreservesForeignTempFile()
    {
        string foreignTempPath = Path.Combine(AppSettings.ConfigDirectory, "appsettings.json.foreign-stale.tmp");
        File.WriteAllText(foreignTempPath, "foreign-temp", System.Text.Encoding.UTF8);
        File.SetLastWriteTimeUtc(foreignTempPath, DateTime.UtcNow.AddMinutes(-10));

        try
        {
            AppSettings.Current.HotKeyKey = "F8";
            AppSettings.Save();

            Assert.True(File.Exists(foreignTempPath));
        }
        finally
        {
            if (File.Exists(foreignTempPath))
            {
                File.Delete(foreignTempPath);
            }
        }
    }

    // ── 常數值驗證 ──────────────────────────────────────────────────────────

    /// <summary>
    /// MaxInputLength 應為 500，對齊 FFXIV 聊天框上限，確保片語內容不超出遊戲限制。
    /// </summary>
    [Fact]
    public void MaxInputLength_Is500()
    {
        Assert.Equal(500, AppSettings.MaxInputLength);
    }

    /// <summary>
    /// MaxPhraseNameLength 應為 50，限制片語名稱長度以確保 UI 顯示空間充足。
    /// </summary>
    [Fact]
    public void MaxPhraseNameLength_Is50()
    {
        Assert.Equal(50, AppSettings.MaxPhraseNameLength);
    }

    /// <summary>
    /// MaxPhraseCount 應為 50，避免片語清單過長影響效能與可用性。
    /// </summary>
    [Fact]
    public void MaxPhraseCount_Is50()
    {
        Assert.Equal(50, AppSettings.MaxPhraseCount);
    }

    /// <summary>
    /// PhotoSafeFrequencyMs 應為 1000ms（1 秒），確保截圖觸發頻率不超過安全上限。
    /// </summary>
    [Fact]
    public void PhotoSafeFrequencyMs_Is1000()
    {
        Assert.Equal(1000, AppSettings.PhotoSafeFrequencyMs);
    }

    /// <summary>
    /// MaxConfigFileSizeBytes 應為 1MB（1,048,576 bytes），防止讀取過大的設定檔導致記憶體問題。
    /// </summary>
    [Fact]
    public void MaxConfigFileSizeBytes_Is1MB()
    {
        Assert.Equal(1 * 1024 * 1024, AppSettings.MaxConfigFileSizeBytes);
    }

    /// <summary>
    /// TaskbarFlashSafeCount 應為 3，限制工作列閃爍次數以避免對光敏感使用者造成不適（A11y）。
    /// </summary>
    [Fact]
    public void TaskbarFlashSafeCount_Is3()
    {
        Assert.Equal(3u, AppSettings.TaskbarFlashSafeCount);
    }

    /// <summary>
    /// TargetFrameTimeMs 應約為 16.6ms（≈60fps），確保遊戲控制器輪詢以目標幀率執行。
    /// </summary>
    [Fact]
    public void TargetFrameTimeMs_IsApproximately16_6()
    {
        Assert.Equal(16.6, AppSettings.TargetFrameTimeMs, precision: 1);
    }
}