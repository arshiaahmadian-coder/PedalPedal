
package com.game.bazaar;

import android.app.Activity;
import android.util.Log;

import com.farsitel.bazaar.updater.BazaarUpdater;

public class BazaarUpdateBridge {

    private static final String TAG = "BazaarUpdater";

    private volatile String state = "IDLE";

    public void checkForUpdate(Activity activity) {

        state = "CHECKING";

        activity.runOnUiThread(() -> {

            try {
                BazaarUpdater.getNewVersionState(
                    activity,
                    result -> {

                        String newState =
                            result.getState().name();

                        if ("UNKNOWN".equals(newState)) {
                            checkLegacyVersion(activity);
                            return;
                        }

                        state = newState;

                        Log.d(TAG, "State: " + state);
                    }
                );

            } catch (Exception e) {

                state = "UNKNOWN";

                Log.e(TAG, "Update check failed", e);
            }
        });
    }

    private void checkLegacyVersion(Activity activity) {

        activity.runOnUiThread(() -> {

            try {
                BazaarUpdater.getLastUpdateState(
                    activity,
                    result -> {

                        if (result.isUpdateNeeded()) {

                            state = "NEW_VERSION_AVAILABLE";

                        } else if (result.isAlreadyUpdated()) {

                            state = "NO_NEW_VERSION";

                        } else {

                            state = "UNKNOWN";

                            Log.e(
                                TAG,
                                "Legacy check failed",
                                result.getError()
                            );
                        }

                        Log.d(TAG, "State: " + state);
                    }
                );

            } catch (Exception e) {

                state = "UNKNOWN";

                Log.e(TAG, "Legacy check failed", e);
            }
        });
    }

    public String getUpdateState() {

        return state;
    }

    public void updateGame(Activity activity) {

        activity.runOnUiThread(() -> {

            try {

                if ("NEW_VERSION_DOWNLOADED".equals(state)) {

                    BazaarUpdater.installDownloadedUpdate(
                        activity,
                        result -> {

                            if (!result.isSuccess()) {

                                activity.runOnUiThread(
                                    () -> openUpdatePage(activity)
                                );
                            }
                        }
                    );

                } else {

                    openUpdatePage(activity);
                }

            } catch (Exception e) {

                Log.e(TAG, "Update failed", e);
            }
        });
    }

    private void openUpdatePage(Activity activity) {

        try {

            BazaarUpdater.updateApplication(activity);

        } catch (Exception e) {

            Log.e(TAG, "Cannot open update page", e);
        }
    }
}
