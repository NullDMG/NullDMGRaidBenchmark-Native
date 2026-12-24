package com.nulldmg.raid;

import android.app.Activity;
import android.view.Display;
import android.view.Window;
import android.view.WindowManager;

// Only the benchmark window is affected. The system can override this request.
public final class RaidDisplay {
    private RaidDisplay() {}

    public static int currentHz(Activity activity) {
        return Math.round(activity.getWindowManager().getDefaultDisplay().getRefreshRate());
    }

    public static int request(Activity activity) {
        Display display = activity.getWindowManager().getDefaultDisplay();
        Display.Mode current = display.getMode();
        Display.Mode fastest = current;
        for (Display.Mode mode : display.getSupportedModes()) {
            if (mode.getPhysicalHeight() == current.getPhysicalHeight()
                    && mode.getPhysicalWidth() == current.getPhysicalWidth()
                    && mode.getRefreshRate() > fastest.getRefreshRate()) {
                fastest = mode;
            }
        }
        final Display.Mode preferred = fastest;
        final int hz = Math.round(preferred.getRefreshRate());
        // Some manufacturers expose only a 60 Hz mode until the game requests high refresh.
        final int target = hz > 60 ? hz : 120;
        activity.runOnUiThread(() -> {
            if (activity.isFinishing() || activity.isDestroyed()) return;
            Window window = activity.getWindow();
            WindowManager.LayoutParams params = window.getAttributes();
            params.preferredDisplayModeId = hz > 60 ? preferred.getModeId() : 0;
            params.preferredRefreshRate = hz > 60 ? preferred.getRefreshRate() : target;
            window.setAttributes(params);
        });
        return target;
    }
}
