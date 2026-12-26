package cl.rafaallendes.squashclash.device;

import android.app.Activity;
import android.content.ActivityNotFoundException;
import android.content.ClipData;
import android.content.Context;
import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Paint;
import android.graphics.Typeface;
import android.media.AudioAttributes;
import android.net.Uri;
import android.os.Build;
import android.os.PowerManager;
import android.os.VibrationEffect;
import android.os.Vibrator;
import android.util.Log;

import androidx.core.content.FileProvider;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;

// The Android side of AndroidDevice.cs. Everything is called from Unity's main thread.
public final class SquashDevice {
    private static final String TAG = "SquashClash";
    private static final AudioAttributes GAME =
            new AudioAttributes.Builder().setUsage(AudioAttributes.USAGE_GAME).build();

    private SquashDevice() { }

    // style: 0 = Firm, 1 = Discreet, like SquashHapticsImpact on the iPhone.
    public static void impact(Context context, int style) {
        Vibrator vibrator = (Vibrator) context.getSystemService(Context.VIBRATOR_SERVICE);
        if (vibrator == null || !vibrator.hasVibrator()) return;
        boolean firm = style == 0;
        long millis = firm ? 20 : 10;
        if (Build.VERSION.SDK_INT >= 29) {
            vibrator.vibrate(VibrationEffect.createPredefined(
                    firm ? VibrationEffect.EFFECT_HEAVY_CLICK : VibrationEffect.EFFECT_TICK), GAME);
        } else if (Build.VERSION.SDK_INT >= 26) {
            vibrator.vibrate(VibrationEffect.createOneShot(millis, firm ? 255 : 90), GAME);
        } else {
            vibrator.vibrate(millis, GAME);
        }
    }

    // PowerManager.THERMAL_STATUS_*, or -1 where Android does not say (9 and older).
    public static int thermalStatus(Context context) {
        if (Build.VERSION.SDK_INT < 29) return -1;
        PowerManager power = (PowerManager) context.getSystemService(Context.POWER_SERVICE);
        return power == null ? -1 : power.getCurrentThermalStatus();
    }

    // A small text file of StreamingAssets, which Android keeps inside the APK.
    public static String readAsset(Context context, String name) throws IOException {
        try (InputStream input = context.getAssets().open(name)) {
            ByteArrayOutputStream bytes = new ByteArrayOutputStream();
            byte[] buffer = new byte[8192];
            int read;
            while ((read = input.read(buffer)) > 0) bytes.write(buffer, 0, read);
            return bytes.toString("UTF-8");
        }
    }

    // False: nothing was opened, and the game copies the text instead.
    public static boolean shareText(Activity activity, String text) {
        if (text == null || text.isEmpty()) return false;
        Intent send = new Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT, text);
        return open(activity, send);
    }

    // The picture of the result, drawn like SquashShareResult does on the iPhone.
    public static boolean shareResult(Activity activity, String brand, String outcome, String score,
                                      String context, String detail, boolean won) {
        Bitmap card = drawResult(brand, outcome, score, context, detail, won);
        try {
            File folder = new File(activity.getCacheDir(), "share");
            if (!folder.isDirectory() && !folder.mkdirs()) return false;
            File file = new File(folder, "result.png");
            try (FileOutputStream output = new FileOutputStream(file)) {
                if (!card.compress(Bitmap.CompressFormat.PNG, 100, output)) return false;
            }
            Uri uri = FileProvider.getUriForFile(activity, activity.getPackageName() + ".squashshare", file);
            Intent send = new Intent(Intent.ACTION_SEND).setType("image/png").putExtra(Intent.EXTRA_STREAM, uri);
            send.setClipData(ClipData.newRawUri(null, uri));
            send.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
            return open(activity, send);
        } catch (IOException error) {
            Log.w(TAG, "The picture of the result could not be written", error);
            return false;
        } finally {
            card.recycle();
        }
    }

    private static boolean open(Activity activity, Intent send) {
        try {
            activity.startActivity(Intent.createChooser(send, null));
            return true;
        } catch (ActivityNotFoundException error) {
            Log.w(TAG, "No share sheet", error);
            return false;
        }
    }

    private static Bitmap drawResult(String brand, String outcome, String score, String context, String detail, boolean won) {
        int paper = Color.rgb(255, 242, 219), ink = Color.rgb(33, 28, 38), courtLine = Color.rgb(194, 61, 46);
        int accent = won ? Color.rgb(209, 227, 66) : paper;
        Bitmap card = Bitmap.createBitmap(1080, 720, Bitmap.Config.ARGB_8888);
        Canvas canvas = new Canvas(card);
        canvas.drawColor(paper);
        Paint fill = new Paint();
        fill.setColor(ink);
        canvas.drawRect(32, 32, 1048, 688, fill);
        fill.setColor(courtLine);
        canvas.drawRect(32, 177, 1048, 183, fill);
        canvas.drawRect(32, 641, 1048, 647, fill);
        Typeface bold = Typeface.DEFAULT_BOLD, regular = Typeface.DEFAULT;
        drawCenteredLine(canvas, brand, 84, 54, bold, paper);
        drawCenteredLine(canvas, outcome, 222, 48, bold, accent);
        drawCenteredLine(canvas, score, 275, 154, bold, paper);
        drawCenteredLine(canvas, context, detail.isEmpty() ? 527 : 488, 35, regular, paper);
        drawCenteredLine(canvas, detail, 552, 32, regular, paper);
        return card;
    }

    private static void drawCenteredLine(Canvas canvas, String text, float top, float size, Typeface face, int color) {
        if (text == null || text.isEmpty()) return;
        final float available = 952;
        Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
        paint.setTypeface(face);
        paint.setColor(color);
        paint.setTextSize(size);
        float width = paint.measureText(text);
        if (width > available) {
            paint.setTextSize((float) Math.floor(size * available / width));
            width = paint.measureText(text);
        }
        canvas.drawText(text, (1080 - width) / 2, top - paint.ascent(), paint);
    }
}
