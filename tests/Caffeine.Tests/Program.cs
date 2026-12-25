using Caffeine.Tests;

TestRunner.Run("controller: idle inactive state makes no calls", ActivityControllerTests.IdleInactiveStateMakesNoCalls);
TestRunner.Run("controller: start acquires once, stop releases once", ActivityControllerTests.TargetStartAcquiresOnceAndStopReleasesOnce);
TestRunner.Run("controller: restart re-acquires after release", ActivityControllerTests.TargetRestartReacquiresAfterRelease);
TestRunner.Run("controller: failed acquire retries and reports error", ActivityControllerTests.FailedAcquireRetriesAndReportsError);
TestRunner.Run("controller: failed acquire error clears when target stops", ActivityControllerTests.FailedAcquireErrorClearsWhenTargetStops);
TestRunner.Run("controller: failed release retries and keeps active state", ActivityControllerTests.FailedReleaseRetriesAndKeepsActiveState);
TestRunner.Run("controller: failed release error clears when target runs again", ActivityControllerTests.FailedReleaseErrorClearsWhenTargetRunsAgain);
TestRunner.Run("controller: reset releases active state and clears errors", ActivityControllerTests.ResetReleasesActiveStateAndClearsErrors);
TestRunner.Run("controller: reset failure stays active for retry", ActivityControllerTests.ResetFailureStaysActiveForRetry);
TestRunner.Run("controller: shutdown releases once and is final", ActivityControllerTests.ShutdownReleasesOnceAndIsFinal);
TestRunner.Run("controller: shutdown when inactive makes no calls", ActivityControllerTests.ShutdownWhenInactiveMakesNoCalls);
TestRunner.Run("controller: shutdown ignores release failure", ActivityControllerTests.ShutdownIgnoresReleaseFailure);

TestRunner.Run("config: missing file loads as unconfigured", ConfigTests.MissingFileLoadsAsUnconfigured);
TestRunner.Run("config: save creates directory and round-trips path", ConfigTests.SaveCreatesDirectoryAndRoundTripsPath);
TestRunner.Run("config: save overwrites existing configuration", ConfigTests.SaveOverwritesExistingConfiguration);
TestRunner.Run("config: malformed files load as unconfigured", ConfigTests.MalformedFilesLoadAsUnconfigured);
TestRunner.Run("config: load accepts hand-edited JSON", ConfigTests.LoadAcceptsHandEditedJson);
TestRunner.Run("config: process name is derived from file name", ConfigTests.ProcessNameIsDerivedFromFileName);

TestRunner.Run("process detector: finds current process by image name", ProcessDetectorTests.FindsCurrentProcessByItsImageName);
TestRunner.Run("process detector: process name match is case-insensitive", ProcessDetectorTests.ProcessNameMatchIsCaseInsensitive);
TestRunner.Run("process detector: missing process is not running", ProcessDetectorTests.MissingProcessIsNotRunning);
TestRunner.Run("process detector: empty or invalid names are not running", ProcessDetectorTests.EmptyOrInvalidNamesAreNotRunning);

TestRunner.Run("tray text: unconfigured message", TrayTextTests.UnconfiguredMessage);
TestRunner.Run("tray text: active and inactive messages name the target", TrayTextTests.ActiveAndInactiveMessagesNameTheTarget);
TestRunner.Run("tray text: error takes precedence", TrayTextTests.ErrorTakesPrecedence);
TestRunner.Run("tray text: tooltip is truncated to NotifyIcon limit", TrayTextTests.TooltipIsTruncatedToNotifyIconLimit);
TestRunner.Run("tray text: short tooltip is not truncated", TrayTextTests.ShortTooltipIsNotTruncated);
TestRunner.Run("tray text: messages contain no em dash", TrayTextTests.MessagesContainNoEmDash);

TestRunner.Run("tray icons: loads distinct active and inactive icons", TrayIconsTests.LoadsDistinctActiveAndInactiveIcons);
TestRunner.Run("tray icons: uses the system small icon size", TrayIconsTests.IconsUseTheSystemSmallIconSize);

TestRunner.Run("startup registration: build command quotes the path", StartupRegistrationTests.BuildCommandQuotesTheExecutablePath);
TestRunner.Run("startup registration: missing value is not enabled", StartupRegistrationTests.MissingValueIsNotEnabled);
TestRunner.Run("startup registration: enable and disable round-trip in throwaway key", StartupRegistrationTests.EnableAndDisableRoundTripInThrowawayKey);
TestRunner.Run("startup registration: empty value is not enabled", StartupRegistrationTests.EmptyValueIsNotEnabled);

return TestRunner.Finish();
