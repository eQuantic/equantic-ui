package tech.probe;

import android.app.assist.AssistStructure;
import android.os.CancellationSignal;
import android.service.autofill.*;
import android.util.Log;
import android.view.autofill.AutofillId;
import android.view.autofill.AutofillValue;
import android.widget.RemoteViews;
import java.util.*;

/** Says what the system told it of a screen, offers ada's sign-in, and says what it was asked to save. */
public class Probe extends AutofillService {
  static final String TAG = "AUTOFILLPROBE";
  final Map<String, AutofillId> ids = new LinkedHashMap<>();
  final Map<String, String> held = new LinkedHashMap<>();

  void walk(AssistStructure.ViewNode node, int left, int top, boolean say) {
    String[] hints = node.getAutofillHints();
    int x = left + node.getLeft(), y = top + node.getTop();
    if (node.getAutofillId() != null && node.getAutofillType() == android.view.View.AUTOFILL_TYPE_TEXT) {
      AutofillValue value = node.getAutofillValue();
      String text = value != null && value.isText() ? value.getTextValue().toString() : "";
      String hint = hints == null ? "none" : String.join("+", hints);
      if (say) Log.i(TAG, "NODE hint=" + hint + " name=" + node.getHint() + " text=" + text + " focused=" + node.isFocused()
          + " box=" + x + "," + y + "," + node.getWidth() + "," + node.getHeight() + " class=" + node.getClassName());
      if (hints != null) { ids.put(hints[0], node.getAutofillId()); held.put(hints[0], text); }
    }
    for (int i = 0; i < node.getChildCount(); i++) walk(node.getChildAt(i), x, y, say);
  }

  void read(List<FillContext> contexts, boolean say) {
    ids.clear(); held.clear();
    AssistStructure structure = contexts.get(contexts.size() - 1).getStructure();
    for (int i = 0; i < structure.getWindowNodeCount(); i++) walk(structure.getWindowNodeAt(i).getRootViewNode(), 0, 0, say);
  }

  @Override public void onFillRequest(FillRequest request, CancellationSignal signal, FillCallback callback) {
    Log.i(TAG, "FILL");
    read(request.getFillContexts(), true);
    AutofillId user = ids.get("username"), password = ids.get("password");
    if (user == null || password == null) { callback.onSuccess(null); return; }
    RemoteViews row = new RemoteViews(getPackageName(), android.R.layout.simple_list_item_1);
    row.setTextViewText(android.R.id.text1, "Fill ada");
    callback.onSuccess(new FillResponse.Builder()
        .addDataset(new Dataset.Builder(row).setValue(user, AutofillValue.forText("ada")).setValue(password, AutofillValue.forText("s3cret")).build())
        .setSaveInfo(new SaveInfo.Builder(SaveInfo.SAVE_DATA_TYPE_PASSWORD, new AutofillId[] { user, password }).build()).build());
  }

  @Override public void onSaveRequest(SaveRequest request, SaveCallback callback) {
    read(request.getFillContexts(), false);
    Log.i(TAG, "SAVE " + held);
    callback.onSuccess();
  }
}
