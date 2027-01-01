package com.atorcam102.orbitworkspace;

import android.app.Activity;
import android.app.Fragment;
import android.content.ContentResolver;
import android.content.Intent;
import android.net.Uri;
import android.os.Bundle;
import java.io.ByteArrayOutputStream;
import java.io.IOException;
import java.io.InputStream;

// Android's built-in document UI grants this one URI. No storage grant or persistent URI is needed.
// The platform fragment works with UnityPlayerActivity without replacing the XR launch activity.
@SuppressWarnings("deprecation")
public final class OrbitPhotoPicker extends Fragment {
    private static final String TAG = "orbit-picker";
    private static final int REQUEST = 240;
    private static final int LIMIT = 12 * 1024 * 1024;
    private static volatile int status;
    private static volatile byte[] selected;

    public static void choose(Activity activity) {
        status = 0;
        selected = null;
        activity.runOnUiThread(() -> {
            try {
                if (activity.isFinishing() || activity.getFragmentManager().findFragmentByTag(TAG) != null) {
                    status = 3;
                    return;
                }
                activity.getFragmentManager().beginTransaction().add(new OrbitPhotoPicker(), TAG).commit();
            } catch (RuntimeException error) {
                status = 3;
            }
        });
    }

    public static int state() { return status; }

    public static byte[] take() {
        byte[] result = selected;
        selected = null;
        return result;
    }

    @Override public void onCreate(Bundle saved) {
        super.onCreate(saved);
        if (saved != null) return;
        Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT);
        intent.addCategory(Intent.CATEGORY_OPENABLE);
        intent.setType("image/*");
        intent.putExtra(Intent.EXTRA_MIME_TYPES, new String[] {"image/jpeg", "image/png"});
        intent.putExtra(Intent.EXTRA_LOCAL_ONLY, true);
        try {
            startActivityForResult(intent, REQUEST);
        } catch (RuntimeException error) {
            status = 3;
            detachPicker();
        }
    }

    private void detachPicker() {
        if (getFragmentManager() != null)
            getFragmentManager().beginTransaction().remove(this).commitAllowingStateLoss();
    }

    @Override public void onActivityResult(int request, int result, Intent data) {
        if (request != REQUEST) return;
        Uri uri = data == null ? null : data.getData();
        if (result != Activity.RESULT_OK || uri == null) {
            status = 2;
        } else if (getActivity() == null || !ContentResolver.SCHEME_CONTENT.equals(uri.getScheme())) {
            status = 3;
        } else {
            ContentResolver resolver = getActivity().getApplicationContext().getContentResolver();
            new Thread(() -> read(resolver, uri), "OrbitPhoto").start();
        }
        detachPicker();
    }

    private static void read(ContentResolver resolver, Uri uri) {
        try (InputStream input = resolver.openInputStream(uri);
             ByteArrayOutputStream copy = new ByteArrayOutputStream()) {
            if (input == null) { status = 3; return; }
            byte[] chunk = new byte[16384];
            int n;
            while ((n = input.read(chunk)) != -1) {
                if (n <= 0 || copy.size() + n > LIMIT) { status = 3; return; }
                copy.write(chunk, 0, n);
            }
            selected = copy.toByteArray();
            status = 1;
        } catch (IOException | RuntimeException error) {
            status = 3;
        }
    }
}
