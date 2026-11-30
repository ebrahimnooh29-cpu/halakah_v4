#pragma warning disable CS0618, CA1416, CA1422

using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Text;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HalaqaAttendance;

public partial class MainActivity
{
    // ============================================================
    // 1. نافذة «⚙️ خيارات متقدمة» بنظام الفئات المنظمة (6 فئات)
    // ============================================================
    private LinearLayout MakeCategoryRow(string title, string subtitle, Action onClick)
    {
        var item = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        item.SetGravity(GravityFlags.CenterVertical);
        item.SetPadding(Dp(12), Dp(11), Dp(12), Dp(11));
        var bg = new GradientDrawable();
        bg.SetCornerRadius(Dp(10));
        bg.SetColor(Color.ParseColor(IsDark ? "#1E2230" : "#F8FAFC"));
        bg.SetStroke(1, Color.ParseColor(ColCardBorder));
        item.Background = bg;
        item.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(8) };

        var textCol = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical,
            LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f)
        };

        var tvMain = new TextView(this) { Text = title, TextSize = 14 };
        tvMain.SetTextColor(Color.ParseColor(ColText));
        tvMain.SetTypeface(null, TypefaceStyle.Bold);

        var tvSub = new TextView(this) { Text = subtitle, TextSize = 11 };
        tvSub.SetTextColor(Color.ParseColor(ColTextSub));
        tvSub.SetPadding(0, Dp(2), 0, 0);

        textCol.AddView(tvMain);
        textCol.AddView(tvSub);

        var tvArrow = new TextView(this) { Text = "◀", TextSize = 14 };
        tvArrow.SetTextColor(Color.ParseColor(ColAccentTitle));
        tvArrow.SetPadding(Dp(8), 0, 0, 0);

        item.AddView(textCol);
        item.AddView(tvArrow);
        item.Click += (s, e) => onClick();
        return item;
    }

    private void OpenAdvancedOptionsDialog()
    {
        var scroll = new ScrollView(this);
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(12), Dp(10), Dp(12), Dp(14));

        int hOff = ArabicHelper.HijriDayOffset;
        string hOffTxt = hOff == 0 ? "تلقائي" : (hOff > 0 ? $"+{hOff} يوم" : $"{hOff} يوم");
        int absMode = AppDatabase.GetAbsenceStartMode(_prefs);

        AlertDialog? menuDialog = null;

        box.AddView(MakeCategoryRow(
            "🗂️ أقسام البطاقة وإعداداتها",
            "إضافة، ترتيب، إجباري، قرآني، والقيم الثابتة (متاحة دائماً)",
            () => { menuDialog?.Dismiss(); OpenAdvFieldsCategoryDialog(); }));

        box.AddView(MakeCategoryRow(
            "📅 التقويم الهجري والغياب وتواريخ الإضافة",
            $"إزاحة الهجري ({hOffTxt}) • {AbsenceStartModeLabels[absMode]}",
            () => { menuDialog?.Dismiss(); OpenAdvCalendarAbsenceCategoryDialog(); }));

        box.AddView(MakeCategoryRow(
            "📖 صيغة التسميع والمراجعة",
            "طريقة الطباعة، القالب المخصص، وإعادة تنسيق السجلات",
            () => { menuDialog?.Dismiss(); OpenAdvRecitationCategoryDialog(); }));

        box.AddView(MakeCategoryRow(
            "📋 القوالب والنماذج وقوالب الشهادات",
            "بطاقة الحضور المزخرفة، الاستئذان، واستيراد شهادات HTML",
            () => { menuDialog?.Dismiss(); OpenAdvTemplatesCategoryDialog(); }));

        box.AddView(MakeCategoryRow(
            "🛡️ التحقق الذكي والمدقق الإملائي والرد الآلي",
            "تصحيح إملاء التجويد، نطاق الآيات الناقص، والمرسلون المعتمدون",
            () => { menuDialog?.Dismiss(); OpenAdvSmartRulesCategoryDialog(); }));

        box.AddView(MakeCategoryRow(
            "💾 حفظ واسترداد إعدادات التطبيق (.json)",
            "تصدير أو استيراد الإعدادات والقوالب كملف مستقل دون بيانات الطلاب",
            () => { menuDialog?.Dismiss(); OpenAdvSettingsBackupCategoryDialog(); }));

        scroll.AddView(box);

        menuDialog = NewDialog()
            .SetTitle("⚙️ خيارات متقدمة")
            .SetView(scroll)
            .SetNegativeButton("إغلاق", (s, e) => { })
            .Create();

        menuDialog.Show();
    }

    // ------------------------------------------------------------
    // الفئة 1: أقسام البطاقة وإعداداتها (مفصولة عن وضع التعديل!)
    // ------------------------------------------------------------
    private void OpenAdvFieldsCategoryDialog()
    {
        var root = new LinearLayout(this) { Orientation = Orientation.Vertical };
        root.SetPadding(Dp(12), Dp(10), Dp(12), Dp(10));

        var addRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        addRow.SetGravity(GravityFlags.CenterVertical);

        var edtNewField = MakeEditText("اسم القسم الجديد (مثل: اسم الحلقة)");
        edtNewField.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = Dp(6) };

        var btnAdd = MakeSmallBtn("➕ إضافة", "#00695C", "#FFFFFF");
        addRow.AddView(edtNewField);
        addRow.AddView(btnAdd);
        root.AddView(addRow);

        var listScroll = new ScrollView(this)
        {
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Dp(360))
        };
        var listHost = new LinearLayout(this) { Orientation = Orientation.Vertical };
        listHost.SetPadding(0, Dp(8), 0, Dp(12));
        listScroll.AddView(listHost);
        root.AddView(listScroll);

        void RenderFields()
        {
            listHost.RemoveAllViews();
            var reqSet = AppDatabase.GetRequiredFields(_prefs);
            var quranSet = AppDatabase.GetQuranFields(_prefs);
            var fixedMap = AppDatabase.GetFixedFieldConfigs(_prefs);
            var fields = _db.GetDynamicFields();

            for (int i = 0; i < fields.Count; i++)
            {
                string f = fields[i];
                var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                row.SetGravity(GravityFlags.CenterVertical);
                row.SetPadding(Dp(6), Dp(6), Dp(6), Dp(6));

                var rBg = new GradientDrawable();
                rBg.SetCornerRadius(Dp(8));
                rBg.SetColor(Color.ParseColor(ColStudentItemBg));
                rBg.SetStroke(1, Color.ParseColor(ColStudentItemBorder));
                row.Background = rBg;
                row.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(6) };

                var tags = new List<string>();
                if (reqSet.Contains(f)) tags.Add("إجباري");
                if (quranSet.Contains(f)) tags.Add("قرآني");
                if (fixedMap.TryGetValue(f, out var fCfg) && !string.IsNullOrWhiteSpace(fCfg.Value))
                    tags.Add(fCfg.OverrideStudent ? $"ثابت: {fCfg.Value}" : $"افتراضي: {fCfg.Value}");

                string tagLine = tags.Count > 0 ? $"\n[{string.Join(" | ", tags)}]" : "";
                var tv = new TextView(this)
                {
                    Text = $"• {f}{tagLine}",
                    TextSize = 13,
                    LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f)
                };
                tv.SetTextColor(Color.ParseColor(tags.Count > 0 ? ColAccentTitle : ColText));
                row.AddView(tv);

                if (i > 0)
                {
                    var btnUp = MakeSmallBtn("⬆", IsDark ? "#232736" : "#ECEFF1", ColText);
                    btnUp.SetPadding(Dp(8), Dp(4), Dp(8), Dp(4));
                    btnUp.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { LeftMargin = Dp(2) };
                    btnUp.Click += (s, e) => { _db.MoveDynamicField(f, -1); RenderFields(); };
                    row.AddView(btnUp);
                }

                if (i < fields.Count - 1)
                {
                    var btnDown = MakeSmallBtn("⬇", IsDark ? "#232736" : "#ECEFF1", ColText);
                    btnDown.SetPadding(Dp(8), Dp(4), Dp(8), Dp(4));
                    btnDown.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { LeftMargin = Dp(2) };
                    btnDown.Click += (s, e) => { _db.MoveDynamicField(f, 1); RenderFields(); };
                    row.AddView(btnDown);
                }

                var btnEd = MakeSmallBtn("تعديل", IsDark ? "#263238" : "#E3F2FD", IsDark ? "#90CAF9" : "#0D47A1");
                btnEd.SetPadding(Dp(9), Dp(4), Dp(9), Dp(4));
                btnEd.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { LeftMargin = Dp(2) };
                btnEd.Click += (s, e) => ShowEditFieldDialog(f, RenderFields);
                row.AddView(btnEd);

                listHost.AddView(row);
            }
        }

        btnAdd.Click += (s, e) =>
        {
            string newF = (edtNewField.Text ?? "").Replace(":", "").Replace("*", "").Replace("_", "").Trim();
            if (_db.AddDynamicField(newF))
            {
                if (_prefs.Contains("PrintableFields"))
                {
                    var pSet = AppDatabase.GetPrintableFields(_prefs, _db.GetDynamicFields());
                    pSet.Add(newF);
                    AppDatabase.SetPrintableFields(_prefs, pSet);
                }
                edtNewField.Text = "";
                RenderFields();
                ShowToast($"✅ تمت إضافة القسم ({newF})");
            }
        };

        RenderFields();

        NewDialog()
            .SetTitle("🗂️ أقسام البطاقة وإعداداتها")
            .SetView(root)
            .SetNegativeButton("رجوع", (s, e) => OpenAdvancedOptionsDialog())
            .Show();
    }

    // ------------------------------------------------------------
    // الفئة 2: التقويم الهجري (±2 يوم) والغياب وتواريخ الإضافة
    // ------------------------------------------------------------
    private void OpenAdvCalendarAbsenceCategoryDialog()
    {
        var scroll = new ScrollView(this);
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(14), Dp(10), Dp(14), Dp(14));

        var tvHTitle = MakeCardTitle("🌙 ضبط التقويم الهجري (حسب رؤية الهلال)");
        box.AddView(tvHTitle);

        var tvHPreview = new TextView(this) { TextSize = 13 };
        tvHPreview.SetTextColor(Color.ParseColor(ColAccentTitle));
        tvHPreview.SetTypeface(null, TypefaceStyle.Bold);
        tvHPreview.SetPadding(0, Dp(4), 0, Dp(8));

        var offRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        int[] offsets = { -2, -1, 0, 1, 2 };
        var offBtns = new Button[offsets.Length];

        void RefreshOffsetButtons()
        {
            int cur = ArabicHelper.HijriDayOffset;
            for (int i = 0; i < offsets.Length; i++)
            {
                bool active = cur == offsets[i];
                var bg = new GradientDrawable();
                bg.SetCornerRadius(Dp(8));
                bg.SetColor(active ? Color.ParseColor("#1B5E20") : Color.ParseColor(IsDark ? "#232736" : "#ECEFF1"));
                offBtns[i].Background = bg;
                offBtns[i].SetTextColor(active ? Color.White : Color.ParseColor(ColText));
            }
            tvHPreview.Text = $"👁️ تاريخ اليوم الهجري: {ArabicHelper.ToHijriFull(DateTime.Now)}";
        }

        for (int i = 0; i < offsets.Length; i++)
        {
            int val = offsets[i];
            string lbl = val == 0 ? "تلقائي" : (val > 0 ? $"+{val}" : val.ToString(CultureInfo.InvariantCulture));
            var b = MakeSmallBtn(lbl, IsDark ? "#232736" : "#ECEFF1", ColText);
            b.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f)
            {
                LeftMargin = i > 0 ? Dp(2) : 0,
                RightMargin = i < offsets.Length - 1 ? Dp(2) : 0
            };
            b.Click += (s, e) =>
            {
                _prefs.Edit()?.PutInt("HijriDayOffset", val)?.Apply();
                ArabicHelper.HijriDayOffset = val;
                RefreshOffsetButtons();
                UpdateHeaderDisplays();
                RefreshCurrentTab();
            };
            offBtns[i] = b;
            offRow.AddView(b);
        }

        box.AddView(offRow);
        box.AddView(tvHPreview);
        RefreshOffsetButtons();

        var tvHNote = new TextView(this)
        {
            Text = "تُطبَّق الإزاحة تلقائياً على العرض والتقارير والقوالب وتحليل التواريخ الهجرية في البطاقات.",
            TextSize = 11
        };
        tvHNote.SetTextColor(Color.ParseColor(ColTextSub));
        tvHNote.SetPadding(0, 0, 0, Dp(12));
        box.AddView(tvHNote);

        var secAbs = MakeSubSectionBox("📅 احتساب الغياب وتواريخ الإضافة");
        int curAbsMode = AppDatabase.GetAbsenceStartMode(_prefs);
        var btnAbsMode = MakeActionBtn($"احتساب الغياب: {AbsenceStartModeLabels[curAbsMode]}", "#1565C0");
        btnAbsMode.Click += (s, e) =>
        {
            int selected = AppDatabase.GetAbsenceStartMode(_prefs);
            NewDialog()
                .SetTitle("اختر بداية احتساب الغياب لكل طالب")
                .SetSingleChoiceItems(AbsenceStartModeLabels, selected, (d, args) =>
                {
                    _prefs.Edit()?
                        .PutInt("AbsenceStartMode", args.Which)?
                        .PutBoolean("CountAbsenceFromFirstAttendance", args.Which == 1)?
                        .Apply();
                    btnAbsMode.Text = $"احتساب الغياب: {AbsenceStartModeLabels[args.Which]}";
                    ShowToast($"تم الاعتماد: {AbsenceStartModeLabels[args.Which]}");
                    (d as Dialog)?.Dismiss();
                })
                .SetNegativeButton("إلغاء", (d, args) => { })
                .Show();
        };
        secAbs.AddView(btnAbsMode);

        var btnManageAddedDates = MakeActionBtn("🗓️ تعديل تواريخ إضافة الطلاب (AddedDate)", "#0277BD");
        btnManageAddedDates.Click += (s, e) => OpenManageStudentAddedDatesDialog();
        secAbs.AddView(btnManageAddedDates);

        box.AddView(secAbs);
        scroll.AddView(box);

        NewDialog()
            .SetTitle("📅 التقويم الهجري والغياب")
            .SetView(scroll)
            .SetNegativeButton("رجوع", (s, e) => OpenAdvancedOptionsDialog())
            .Show();
    }

    // ------------------------------------------------------------
    // الفئة 3: صيغة التسميع والمراجعة
    // ------------------------------------------------------------
    private void OpenAdvRecitationCategoryDialog()
    {
        var scroll = new ScrollView(this);
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(14), Dp(10), Dp(14), Dp(14));

        int curPrintMode = AppDatabase.GetRecitationPrintMode(_prefs);
        var btnPrintMode = MakeActionBtn($"طريقة الطباعة: {PrintModeLabels[curPrintMode]}", "#00695C");
        int curFmtStyle = AppDatabase.GetRecitationFormatStyle(_prefs);
        var btnFmtPreset = MakeActionBtn($"الصيغة الجاهزة: {OfficialFormatStyleLabels[curFmtStyle]}", "#2E7D32");
        var edtCustomFmt = MakeEditText(
            "قالب مخصص (اختياري): {السورة} {البداية} إلى {النهاية}",
            AppDatabase.GetRecitationCustomTemplate(_prefs));

        var tvFmtPreview = new TextView(this) { TextSize = 12 };
        tvFmtPreview.SetTextColor(Color.ParseColor(ColAccentTitle));
        tvFmtPreview.SetPadding(Dp(6), Dp(6), Dp(6), Dp(2));

        void RefreshRecitationPreview()
        {
            int pm = AppDatabase.GetRecitationPrintMode(_prefs);
            int fs = AppDatabase.GetRecitationFormatStyle(_prefs);
            string custom = edtCustomFmt.Text?.Trim() ?? "";
            string sample = QuranParser.FormatSurahRange(38, 57, 65, "", fs, pm, custom);
            tvFmtPreview.Text = $"👁️ معاينة مباشرة: {sample}";
        }

        btnPrintMode.Click += (s, e) =>
        {
            int cur = AppDatabase.GetRecitationPrintMode(_prefs);
            NewDialog()
                .SetTitle("طريقة طباعة التسميع والمراجعة")
                .SetSingleChoiceItems(PrintModeLabels, cur, (d, args) =>
                {
                    _prefs.Edit()?.PutInt("RecitationPrintMode", args.Which)?.Apply();
                    btnPrintMode.Text = $"طريقة الطباعة: {PrintModeLabels[args.Which]}";
                    RefreshRecitationPreview();
                    (d as Dialog)?.Dismiss();
                })
                .SetNegativeButton("إلغاء", (d, args) => { })
                .Show();
        };

        btnFmtPreset.Click += (s, e) =>
        {
            int cur = AppDatabase.GetRecitationFormatStyle(_prefs);
            NewDialog()
                .SetTitle("اختر الصيغة الرسمية لعرض التسميع")
                .SetSingleChoiceItems(OfficialFormatStyleLabels, cur, (d, args) =>
                {
                    _prefs.Edit()?.PutInt("RecitationFormatStyle", args.Which)?.Apply();
                    btnFmtPreset.Text = $"الصيغة الجاهزة: {OfficialFormatStyleLabels[args.Which]}";
                    RefreshRecitationPreview();
                    (d as Dialog)?.Dismiss();
                })
                .SetNegativeButton("إلغاء", (d, args) => { })
                .Show();
        };

        edtCustomFmt.TextChanged += (s, e) => RefreshRecitationPreview();

        box.AddView(btnPrintMode);
        box.AddView(btnFmtPreset);

        var tvCustomFmtLbl = new TextView(this)
        {
            Text = "قالب التسميع المخصص ({السورة} ، {البداية} ، {النهاية}):",
            TextSize = 12
        };
        tvCustomFmtLbl.SetTextColor(Color.ParseColor(ColTextSub));
        tvCustomFmtLbl.SetPadding(0, Dp(6), 0, 0);
        box.AddView(tvCustomFmtLbl);
        box.AddView(edtCustomFmt);
        box.AddView(tvFmtPreview);
        RefreshRecitationPreview();

        var tvFmtFieldsLbl = new TextView(this)
        {
            Text = "الأقسام القرآنية التي يُطبّق عليها توحيد الصيغة:",
            TextSize = 13
        };
        tvFmtFieldsLbl.SetTextColor(Color.ParseColor(ColAccentTitle));
        tvFmtFieldsLbl.SetTypeface(null, TypefaceStyle.Bold);
        tvFmtFieldsLbl.SetPadding(0, Dp(8), 0, Dp(2));
        box.AddView(tvFmtFieldsLbl);

        var fmtFieldsSet = AppDatabase.GetFormattedQuranFields(_prefs);
        foreach (var qf in AppDatabase.GetQuranFields(_prefs).ToList())
        {
            string capturedQf = qf;
            var cb = new CheckBox(this) { Text = qf, Checked = fmtFieldsSet.Contains(qf) };
            cb.SetTextColor(Color.ParseColor(ColText));
            cb.CheckedChange += (s, e) =>
            {
                var curSet = AppDatabase.GetFormattedQuranFields(_prefs);
                if (e.IsChecked) curSet.Add(capturedQf);
                else curSet.Remove(capturedQf);
                _prefs.Edit()?.PutString("FormattedQuranFields", string.Join("|", curSet))?.Apply();
            };
            box.AddView(cb);
        }

        var btnReformatAll = MakeActionBtn("🔄 إعادة تنسيق جميع السجلات السابقة", "#4527A0");
        btnReformatAll.Click += (s, e) =>
        {
            _prefs.Edit()?.PutString("RecitationCustomTemplate", edtCustomFmt.Text?.Trim() ?? "")?.Apply();
            ConfirmCriticalAction(
                "تأكيد إعادة تنسيق كل السجلات",
                "سيتم تطبيق صيغة التسميع وطريقة الطباعة والقيم الثابتة الحالية على جميع السجلات المحفوظة سابقاً. هل تريد المتابعة؟",
                "نعم، أعد التنسيق",
                () =>
                {
                    var loading = ShowLoadingDialog("⏳ جاري إعادة تنسيق جميع السجلات...");
                    Task.Run(() =>
                    {
                        int count = 0;
                        Exception? err = null;
                        try { count = _db.ReformatAllAttendanceRecords(this); }
                        catch (Exception ex) { err = ex; }

                        RunOnUiThread(() =>
                        {
                            try { loading.Dismiss(); } catch { }
                            RefreshCurrentTab();
                            ShowToast(err != null ? $"خطأ: {err.Message}" : $"✅ تم إعادة تنسيق {count} سجل بنجاح", ToastLength.Long);
                        });
                    });
                });
        };
        box.AddView(btnReformatAll);
        scroll.AddView(box);

        NewDialog()
            .SetTitle("📖 صيغة التسميع والمراجعة")
            .SetView(scroll)
            .SetPositiveButton("حفظ", (s, e) =>
            {
                _prefs.Edit()?.PutString("RecitationCustomTemplate", edtCustomFmt.Text?.Trim() ?? "")?.Apply();
                ShowToast("✅ تم حفظ صيغة التسميع");
                OpenAdvancedOptionsDialog();
            })
            .SetNegativeButton("رجوع", (s, e) => OpenAdvancedOptionsDialog())
            .Show();
    }

    // ------------------------------------------------------------
    // الفئة 4: القوالب والنماذج وقوالب الشهادات الخارجية (HTML -> PDF)
    // ------------------------------------------------------------
    private void OpenAdvTemplatesCategoryDialog()
    {
        var scroll = new ScrollView(this);
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(12), Dp(10), Dp(12), Dp(14));

        var secCerts = MakeSubSectionBox("📜 قوالب الشهادات الخارجية (.html → PDF)");
        var certsHost = new LinearLayout(this) { Orientation = Orientation.Vertical };
        secCerts.AddView(certsHost);

        void RenderCertTemplates()
        {
            certsHost.RemoveAllViews();
            var list = _db.GetCertificateTemplates();
            foreach (var tpl in list)
            {
                var captured = tpl;
                var row = new LinearLayout(this) { Orientation = Orientation.Vertical };
                row.SetPadding(Dp(10), Dp(8), Dp(10), Dp(8));
                var bg = new GradientDrawable();
                bg.SetCornerRadius(Dp(8));
                bg.SetColor(Color.ParseColor(ColStudentItemBg));
                bg.SetStroke(1, Color.ParseColor(ColStudentItemBorder));
                row.Background = bg;
                row.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(6) };

                var tvName = new TextView(this)
                {
                    Text = $"{(tpl.IsDefault ? "✅ " : "📄 ")}{tpl.Name}" + (tpl.IsDefault ? "  (الافتراضي)" : ""),
                    TextSize = 13
                };
                tvName.SetTextColor(Color.ParseColor(tpl.IsDefault ? ColAccentTitle : ColText));
                tvName.SetTypeface(null, TypefaceStyle.Bold);
                row.AddView(tvName);

                var btnRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                if (!tpl.IsDefault)
                {
                    var btnDef = MakeSmallBtn("تعيين كافتراضي", ColTabActiveBg, ColTabActiveTxt);
                    btnDef.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { LeftMargin = Dp(4), TopMargin = Dp(4) };
                    btnDef.Click += (s, e) => { _db.SetDefaultCertificateTemplate(captured.Id); RenderCertTemplates(); ShowToast("✅ تم تعيين القالب الافتراضي"); };
                    btnRow.AddView(btnDef);
                }

                var btnEditTpl = MakeSmallBtn("✏️ تعديل", IsDark ? "#263238" : "#E3F2FD", IsDark ? "#90CAF9" : "#0D47A1");
                btnEditTpl.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { LeftMargin = Dp(4), TopMargin = Dp(4) };
                btnEditTpl.Click += (s, e) => OpenEditCertificateTemplateDialog(captured, RenderCertTemplates);
                btnRow.AddView(btnEditTpl);

                if (!tpl.IsBuiltIn)
                {
                    var btnDelTpl = MakeSmallBtn("🗑️ حذف", IsDark ? "#3B1F23" : "#FFEBEE", IsDark ? "#EF9A9A" : "#B71C1C");
                    btnDelTpl.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(4) };
                    btnDelTpl.Click += (s, e) =>
                    {
                        ConfirmCriticalAction("حذف قالب الشهادة", $"هل تريد حذف القالب ({captured.Name})؟", "نعم، احذفه", () =>
                        {
                            _db.DeleteCertificateTemplate(captured.Id);
                            RenderCertTemplates();
                        });
                    };
                    btnRow.AddView(btnDelTpl);
                }
                row.AddView(btnRow);
                certsHost.AddView(row);
            }
        }

        RenderCertTemplates();

        var btnImportCert = MakeActionBtn("📥 استيراد قالب شهادة جديد (.html)", "#9E7628");
        btnImportCert.Click += (s, e) =>
        {
            var intent = new Intent(Intent.ActionOpenDocument);
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType("*/*");
            intent.PutExtra(Intent.ExtraMimeTypes, new[] { "text/html", "text/plain", "application/octet-stream" });
            StartActivityForResult(intent, RequestPickImportCertHtml);
        };
        secCerts.AddView(btnImportCert);

        var tvVarsHint = new TextView(this)
        {
            Text = "المتغيرات المدعومة في قوالب HTML:\n{اسم_الطالب} {اسم_الحلقة} {شيخ_الحلقة} {اللقب} {نص_التكريم} {الفترة} {عدد_الآيات} {نسبة_الحضور} {التاريخ_الهجري} {التاريخ_الميلادي} {السورة_المتممة}",
            TextSize = 11
        };
        tvVarsHint.SetTextColor(Color.ParseColor(ColTextSub));
        tvVarsHint.SetPadding(0, Dp(6), 0, 0);
        secCerts.AddView(tvVarsHint);
        box.AddView(secCerts);

        var secCards = MakeSubSectionBox("📋 قوالب بطاقات الحضور والاستئذان الجاهزة");
        var lblAtt = new TextView(this) { Text = "قالب بطاقة الحضور المزخرفة ({اليوم} {التاريخ_الميلادي} {التاريخ_الهجري} {اسم الحلقة} {شيخ الحلقة}):", TextSize = 12 };
        lblAtt.SetTextColor(Color.ParseColor(ColTextSub));
        string curAttTpl = _prefs.GetString("TemplateAttendanceCard", AppDatabase.DefaultAttendanceCardTemplate) ?? AppDatabase.DefaultAttendanceCardTemplate;
        var edtAttTpl = MakeEditText("قالب بطاقة الحضور", curAttTpl, InputTypes.ClassText | InputTypes.TextFlagMultiLine);
        EnableInnerVerticalScroll(edtAttTpl, 5, 10);

        var lblExc = new TextView(this) { Text = "\nقالب بطاقة الاستئذان:", TextSize = 12 };
        lblExc.SetTextColor(Color.ParseColor(ColTextSub));
        string curExcTpl = _prefs.GetString("TemplateExcuseCard", AppDatabase.DefaultExcuseCardTemplate) ?? AppDatabase.DefaultExcuseCardTemplate;
        var edtExcTpl = MakeEditText("قالب بطاقة الاستئذان", curExcTpl, InputTypes.ClassText | InputTypes.TextFlagMultiLine);
        EnableInnerVerticalScroll(edtExcTpl, 3, 7);

        var btnResetCards = MakeSmallBtn("↩️ استعادة القوالب الافتراضية", IsDark ? "#232736" : "#ECEFF1", ColText);
        btnResetCards.Click += (s, e) =>
        {
            edtAttTpl.Text = AppDatabase.DefaultAttendanceCardTemplate;
            edtExcTpl.Text = AppDatabase.DefaultExcuseCardTemplate;
            ShowToast("تمت استعادة النصوص الافتراضية — اضغط حفظ للاعتماد");
        };

        secCards.AddView(lblAtt);
        secCards.AddView(edtAttTpl);
        secCards.AddView(lblExc);
        secCards.AddView(edtExcTpl);
        secCards.AddView(btnResetCards);
        box.AddView(secCards);

        scroll.AddView(box);

        NewDialog()
            .SetTitle("📋 القوالب وقوالب الشهادات")
            .SetView(scroll)
            .SetPositiveButton("حفظ القوالب", (s, e) =>
            {
                _prefs.Edit()?
                    .PutString("TemplateAttendanceCard", edtAttTpl.Text ?? "")?
                    .PutString("TemplateExcuseCard", edtExcTpl.Text ?? "")?
                    .Apply();
                ShowToast("✅ تم حفظ قوالب البطاقات");
                OpenAdvancedOptionsDialog();
            })
            .SetNegativeButton("رجوع", (s, e) => OpenAdvancedOptionsDialog())
            .Show();
    }

    private void OpenEditCertificateTemplateDialog(CertificateTemplateRecord tpl, Action onSaved)
    {
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(14), Dp(10), Dp(14), Dp(10));

        var edtName = MakeEditText("اسم القالب", tpl.Name);
        var edtHtml = MakeEditText("كود HTML للشهادة", tpl.HtmlContent, InputTypes.ClassText | InputTypes.TextFlagMultiLine);
        EnableInnerVerticalScroll(edtHtml, 8, 14);
        box.AddView(edtName);
        box.AddView(edtHtml);

        NewDialog()
            .SetTitle($"✏️ تعديل قالب: {tpl.Name}")
            .SetView(box)
            .SetPositiveButton("حفظ", (s, e) =>
            {
                string n = string.IsNullOrWhiteSpace(edtName.Text) ? tpl.Name : edtName.Text.Trim();
                string h = string.IsNullOrWhiteSpace(edtHtml.Text) ? tpl.HtmlContent : edtHtml.Text;
                _db.UpdateCertificateTemplate(tpl.Id, n, h);
                onSaved();
                ShowToast("✅ تم تحديث قالب الشهادة");
            })
            .SetNegativeButton("إلغاء", (s, e) => { })
            .Show();
    }

    // ------------------------------------------------------------
    // الفئة 5: التحقق الذكي والمدقق الإملائي والرد الآلي
    // ------------------------------------------------------------
    private void OpenAdvSmartRulesCategoryDialog()
    {
        var scroll = new ScrollView(this);
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(14), Dp(10), Dp(14), Dp(14));

        var swTajweedSpell = MakeSwitch(
            "✍️ مدقق إملائي تلقائي لخانة التجويد (يصحح الكلمات الخاطئة فقط)",
            _prefs.GetBoolean("DevTajweedSpellCheck", true));
        swTajweedSpell.CheckedChange += (s, e) =>
            _prefs.Edit()?.PutBoolean("DevTajweedSpellCheck", e.IsChecked)?.Apply();
        box.AddView(swTajweedSpell);

        var btnCustomTajDict = MakeSmallBtn("📖 إضافة مصطلحات تجويد مخصصة (كلمة = التصحيح)", IsDark ? "#263238" : "#E3F2FD", IsDark ? "#90CAF9" : "#0D47A1");
        btnCustomTajDict.Click += (s, e) => OpenCustomTajweedDictDialog();
        box.AddView(btnCustomTajDict);

        var swFuzzyHeaders = MakeSwitch(
            "التسامح الإملائي لعناوين الأقسام بدون نقطتين",
            _prefs.GetBoolean("DevFuzzyHeaders", false));
        swFuzzyHeaders.CheckedChange += (s, e) =>
            _prefs.Edit()?.PutBoolean("DevFuzzyHeaders", e.IsChecked)?.Apply();
        box.AddView(swFuzzyHeaders);

        var swSenderMismatch = MakeSwitch(
            "فحص تطابق اسم البطاقة مع المرسل (يراعي الأرقام المشتركة)",
            _prefs.GetBoolean("DevCheckSenderMismatch", false));
        swSenderMismatch.CheckedChange += (s, e) =>
            _prefs.Edit()?.PutBoolean("DevCheckSenderMismatch", e.IsChecked)?.Apply();
        box.AddView(swSenderMismatch);

        var swIncompleteRange = MakeSwitch(
            "تحويل نطاق الآيات الناقص مثل ص(60»» لصندوق المراجعة",
            _prefs.GetBoolean("DevCheckIncompleteRange", true));
        swIncompleteRange.CheckedChange += (s, e) =>
            _prefs.Edit()?.PutBoolean("DevCheckIncompleteRange", e.IsChecked)?.Apply();
        box.AddView(swIncompleteRange);

        var swSurahJump = MakeSwitch(
            "تحويل القفزة الكبيرة بين السور (> 5 سور) للمراجعة",
            _prefs.GetBoolean("DevCheckSurahJump", false));
        swSurahJump.CheckedChange += (s, e) =>
            _prefs.Edit()?.PutBoolean("DevCheckSurahJump", e.IsChecked)?.Apply();
        box.AddView(swSurahJump);

        bool seqEnabled = _prefs.GetBoolean("DevCheckSurahSequence", true);
        var swSurahSeq = MakeSwitch("تنبيه عدم إكمال السورة أو تخطّي/تكرار/عكس مسار السور", seqEnabled);
        box.AddView(swSurahSeq);

        var swAutoReplySeq = MakeSwitch("↪ تفعيل الرد الآلي لهذا التنبيه في المجموعة", _prefs.GetBoolean("AutoReplySurahSequence", false));
        swAutoReplySeq.SetPadding(Dp(18), Dp(4), 0, Dp(6));
        swAutoReplySeq.Visibility = seqEnabled ? ViewStates.Visible : ViewStates.Gone;
        box.AddView(swAutoReplySeq);

        var swAutoReply = MakeSwitch("الرد التلقائي على أخطاء آيات التسميع في المجموعة", _prefs.GetBoolean("AutoReplyRecitationErrors", false));
        box.AddView(swAutoReply);

        var replyBox = new LinearLayout(this) { Orientation = Orientation.Vertical };
        var tvTplTitle = new TextView(this) { Text = "\nقالب الرد التلقائي ({الاسم} ، {التنبيه}):", TextSize = 13 };
        tvTplTitle.SetTextColor(Color.ParseColor(ColAccentTitle));
        tvTplTitle.SetTypeface(null, TypefaceStyle.Bold);
        replyBox.AddView(tvTplTitle);

        string defaultTpl = "⚠️ تنبيه للأخ ({الاسم}):\n{التنبيه}\nيرجى مراجعة التسميع وتصحيحه مشكوراً.";
        var edtTpl = MakeEditText("نص قالب الرد التلقائي", _prefs.GetString("TemplateAutoReply", defaultTpl) ?? defaultTpl, InputTypes.ClassText | InputTypes.TextFlagMultiLine);
        EnableInnerVerticalScroll(edtTpl, 3, 6);
        replyBox.AddView(edtTpl);

        void SyncReplyBoxVisibility()
        {
            bool show = (swSurahSeq.Checked && swAutoReplySeq.Checked) || swAutoReply.Checked;
            replyBox.Visibility = show ? ViewStates.Visible : ViewStates.Gone;
        }

        swSurahSeq.CheckedChange += (s, e) =>
        {
            _prefs.Edit()?.PutBoolean("DevCheckSurahSequence", e.IsChecked)?.Apply();
            swAutoReplySeq.Visibility = e.IsChecked ? ViewStates.Visible : ViewStates.Gone;
            SyncReplyBoxVisibility();
        };
        swAutoReplySeq.CheckedChange += (s, e) =>
        {
            _prefs.Edit()?.PutBoolean("AutoReplySurahSequence", e.IsChecked)?.Apply();
            SyncReplyBoxVisibility();
        };
        swAutoReply.CheckedChange += (s, e) =>
        {
            _prefs.Edit()?.PutBoolean("AutoReplyRecitationErrors", e.IsChecked)?.Apply();
            SyncReplyBoxVisibility();
        };
        SyncReplyBoxVisibility();
        box.AddView(replyBox);

        var proxiesCount = AppDatabase.GetAuthorizedProxySenders(_prefs).Count;
        var btnProxies = MakeActionBtn($"🤝 إدارة المرسلين المعتمدين بالنيابة ({proxiesCount})", "#0277BD");
        btnProxies.Click += (s, e) => OpenAuthorizedProxiesDialog();
        box.AddView(btnProxies);

        scroll.AddView(box);

        NewDialog()
            .SetTitle("🛡️ التحقق الذكي والمدقق الإملائي")
            .SetView(scroll)
            .SetPositiveButton("حفظ", (s, e) =>
            {
                _prefs.Edit()?.PutString("TemplateAutoReply", edtTpl.Text?.Trim() ?? "")?.Apply();
                ShowToast("✅ تم حفظ قواعد التحقق والمدقق");
                OpenAdvancedOptionsDialog();
            })
            .SetNegativeButton("رجوع", (s, e) => OpenAdvancedOptionsDialog())
            .Show();
    }

    private void OpenCustomTajweedDictDialog()
    {
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(14), Dp(10), Dp(14), Dp(10));

        var tvHint = new TextView(this)
        {
            Text = "أضف في كل سطر مصطلحاً صحيحاً (مثل: الشاطبية) أو قاعدة تصحيح بصيغة (خطأ = صواب) مثل:\nالشاطبيه = الشاطبية",
            TextSize = 12
        };
        tvHint.SetTextColor(Color.ParseColor(ColTextSub));
        box.AddView(tvHint);

        var edt = MakeEditText("كلمة_خاطئة = التصحيح", _prefs.GetString("CustomTajweedDict", "") ?? "", InputTypes.ClassText | InputTypes.TextFlagMultiLine);
        EnableInnerVerticalScroll(edt, 5, 10);
        box.AddView(edt);

        NewDialog()
            .SetTitle("📖 قاموس التجويد المخصص")
            .SetView(box)
            .SetPositiveButton("حفظ", (s, e) =>
            {
                _prefs.Edit()?.PutString("CustomTajweedDict", edt.Text?.Trim() ?? "")?.Apply();
                ShowToast("✅ تم حفظ المصطلحات المخصصة للمدقق");
            })
            .SetNegativeButton("إلغاء", (s, e) => { })
            .Show();
    }

    private void OpenAuthorizedProxiesDialog()
    {
        var scroll = new ScrollView(this)
        {
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Dp(320))
        };
        var host = new LinearLayout(this) { Orientation = Orientation.Vertical };
        host.SetPadding(Dp(12), Dp(8), Dp(12), Dp(12));
        scroll.AddView(host);

        void RenderProxies()
        {
            host.RemoveAllViews();
            var list = AppDatabase.GetAuthorizedProxySenders(_prefs);
            if (list.Count == 0)
            {
                var tvE = new TextView(this) { Text = "لا يوجد مرسلون معتمدون بالنيابة حالياً.", TextSize = 13 };
                tvE.SetTextColor(Color.ParseColor(ColTextSub));
                host.AddView(tvE);
                return;
            }

            foreach (var p in list)
            {
                string rawPair = p.RawPair;
                var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                row.SetGravity(GravityFlags.CenterVertical);
                row.SetPadding(Dp(10), Dp(8), Dp(10), Dp(8));
                var bg = new GradientDrawable();
                bg.SetCornerRadius(Dp(8));
                bg.SetColor(Color.ParseColor(ColStudentItemBg));
                bg.SetStroke(1, Color.ParseColor(ColStudentItemBorder));
                row.Background = bg;
                row.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(6) };

                var tv = new TextView(this)
                {
                    Text = p.DisplayLabel,
                    TextSize = 13,
                    LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f)
                };
                tv.SetTextColor(Color.ParseColor(ColText));
                row.AddView(tv);

                var btnDel = MakeSmallBtn("حذف", IsDark ? "#3B1F23" : "#FFEBEE", IsDark ? "#EF9A9A" : "#B71C1C");
                btnDel.Click += (s, e) =>
                {
                    AppDatabase.RemoveAuthorizedProxySender(_prefs, rawPair);
                    RenderProxies();
                    ShowToast("تم إلغاء الاعتماد");
                };
                row.AddView(btnDel);
                host.AddView(row);
            }
        }

        RenderProxies();

        NewDialog()
            .SetTitle("🤝 المرسلون المعتمدون بالنيابة")
            .SetView(scroll)
            .SetNegativeButton("إغلاق", (s, e) => { })
            .Show();
    }

    // ------------------------------------------------------------
    // الفئة 6: حفظ واسترداد إعدادات التطبيق (.json)
    // ------------------------------------------------------------
    private void OpenAdvSettingsBackupCategoryDialog()
    {
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(14), Dp(10), Dp(14), Dp(14));

        var tvDesc = new TextView(this)
        {
            Text = "يحفظ هذا الخيار كافة إعداداتك وقوالبك وأقسامك وقواعد التحقق وضبط الهجري في ملف (.json) مستقل دون مشاركة بيانات طلابك، ويمكنك استرداده في أي وقت أو إرساله لمشرف حلقة أخرى.",
            TextSize = 13
        };
        tvDesc.SetTextColor(Color.ParseColor(ColTextSub));
        box.AddView(tvDesc);

        var btnExport = MakeActionBtn("📤 تصدير إعدادات التطبيق (.json)", "#1565C0");
        btnExport.Click += (s, e) =>
        {
            string json = AppDatabase.ExportSettingsJson(_prefs);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            string fileName = $"Halaqa_Settings_{DateTime.Now:yyyy-MM-dd}.json";
            var (uri, path) = FileExportHelper.SaveToDownloads(this, fileName, "application/json", bytes);
            ShowToast($"✅ تم تصدير الإعدادات إلى:\n{path}", ToastLength.Long);
            FileExportHelper.ShareFile(this, uri, "application/json", "مشاركة ملف إعدادات التطبيق");
        };

        var btnImport = MakeActionBtn("📥 استرداد إعدادات التطبيق (.json)", "#2E7D32");
        btnImport.Click += (s, e) =>
        {
            var intent = new Intent(Intent.ActionOpenDocument);
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType("*/*");
            intent.PutExtra(Intent.ExtraMimeTypes, new[] { "application/json", "text/plain", "application/octet-stream" });
            StartActivityForResult(intent, RequestPickImportSettingsJson);
        };

        box.AddView(btnExport);
        box.AddView(btnImport);

        NewDialog()
            .SetTitle("💾 حفظ واسترداد إعدادات التطبيق")
            .SetView(box)
            .SetNegativeButton("رجوع", (s, e) => OpenAdvancedOptionsDialog())
            .Show();
    }

    private void HandleSettingsJsonImportUri(Android.Net.Uri uri)
    {
        try
        {
            using var stream = ContentResolver?.OpenInputStream(uri);
            if (stream == null) { ShowToast("تعذر قراءة الملف"); return; }
            using var reader = new StreamReader(stream, Encoding.UTF8);
            string json = reader.ReadToEnd();
            var (ok, _, msg) = AppDatabase.ImportSettingsJson(_prefs, json);
            ShowToast(msg, ToastLength.Long);
            if (ok) Recreate();
        }
        catch (Exception ex)
        {
            ShowToast($"خطأ في استرداد الإعدادات: {ex.Message}", ToastLength.Long);
        }
    }

    private void HandleCertTemplateImportUri(Android.Net.Uri uri)
    {
        try
        {
            using var stream = ContentResolver?.OpenInputStream(uri);
            if (stream == null) { ShowToast("تعذر قراءة ملف القالب"); return; }
            using var reader = new StreamReader(stream, Encoding.UTF8);
            string html = reader.ReadToEnd();
            if (string.IsNullOrWhiteSpace(html) || (!html.Contains("<html", StringComparison.OrdinalIgnoreCase) && !html.Contains("<div", StringComparison.OrdinalIgnoreCase)))
            {
                ShowToast("الملف المختار لا يبدو كقالب HTML صالح للشهادة", ToastLength.Long);
                return;
            }
            string displayName = WhatsAppChatImporter.GetDisplayName(this, uri);
            if (string.IsNullOrWhiteSpace(displayName)) displayName = $"شهادة مستوردة ({DateTime.Now:MM-dd})";
            if (displayName.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
                displayName = displayName.Substring(0, displayName.Length - 5);

            int newId = _db.ImportCertificateTemplate(displayName, html);
            _db.SetDefaultCertificateTemplate(newId);
            ShowToast($"✅ تم استيراد قالب الشهادة ({displayName}) وتعيينه كافتراضي!", ToastLength.Long);
        }
        catch (Exception ex)
        {
            ShowToast($"خطأ أثناء استيراد القالب: {ex.Message}", ToastLength.Long);
        }
    }

    // ============================================================
    // 2. سلة المحذوفات الذكية (3 أيام)
    // ============================================================
    private void UpdateTrashBinButton()
    {
        if (_btnTrashBin == null) return;
        int cnt = _db.GetTrashStudentsCount();
        if (cnt > 0)
        {
            _btnTrashBin.Visibility = ViewStates.Visible;
            _btnTrashBin.Text = $"🗑️ سلة المحذوفات ({cnt} طالب — تُحذف نهائياً بعد 3 أيام)";
        }
        else
        {
            _btnTrashBin.Visibility = ViewStates.Gone;
        }
    }

    private void OpenTrashBinDialog()
    {
        var items = _db.GetTrashStudents();
        if (items.Count == 0)
        {
            UpdateTrashBinButton();
            ShowToast("سلة المحذوفات فارغة");
            return;
        }

        var scroll = new ScrollView(this)
        {
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Dp(380))
        };
        var host = new LinearLayout(this) { Orientation = Orientation.Vertical };
        host.SetPadding(Dp(12), Dp(8), Dp(12), Dp(12));
        scroll.AddView(host);

        AlertDialog? dlg = null;

        void RenderTrash()
        {
            host.RemoveAllViews();
            var fresh = _db.GetTrashStudents();
            UpdateTrashBinButton();
            if (fresh.Count == 0)
            {
                dlg?.Dismiss();
                ShowToast("سلة المحذوفات فارغة الآن");
                return;
            }

            foreach (var t in fresh)
            {
                var captured = t;
                var card = new LinearLayout(this) { Orientation = Orientation.Vertical };
                card.SetPadding(Dp(10), Dp(8), Dp(10), Dp(8));
                var bg = new GradientDrawable();
                bg.SetCornerRadius(Dp(8));
                bg.SetColor(Color.ParseColor(ColStudentItemBg));
                bg.SetStroke(1, Color.ParseColor(ColStudentItemBorder));
                card.Background = bg;
                card.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(8) };

                var tvName = new TextView(this)
                {
                    Text = $"👤 {t.Name}\n⏳ {t.RemainingTimeLabel()}  |  📅 {t.RecordCount} سجل حضور محفوظ",
                    TextSize = 13
                };
                tvName.SetTextColor(Color.ParseColor(ColText));
                card.AddView(tvName);

                var btnRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                btnRow.SetPadding(0, Dp(6), 0, 0);

                var btnRestore = MakeSmallBtn("♻️ استعادة الطالب وسجلاته", "#2E7D32", "#FFFFFF");
                btnRestore.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.4f) { LeftMargin = Dp(4) };
                btnRestore.Click += (s, e) =>
                {
                    _db.RestoreTrashStudent(captured.Id);
                    RefreshCurrentTab();
                    RenderTrash();
                    ShowToast($"♻️ تمت استعادة ({captured.Name}) بكامل سجلاته!");
                };

                var btnPermDel = MakeSmallBtn("🗑️ حذف نهائي", "#C62828", "#FFFFFF");
                btnPermDel.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 0.9f) { RightMargin = Dp(4) };
                btnPermDel.Click += (s, e) =>
                {
                    ConfirmCriticalAction("حذف نهائي الآن", $"سيتم حذف ({captured.Name}) وسجلاته نهائياً دون إمكانية الاستعادة. هل أنت متأكد؟", "نعم، احذف نهائياً", () =>
                    {
                        _db.DeleteTrashStudentPermanently(captured.Id);
                        RenderTrash();
                        ShowToast("تم الحذف النهائي");
                    });
                };

                btnRow.AddView(btnRestore);
                btnRow.AddView(btnPermDel);
                card.AddView(btnRow);
                host.AddView(card);
            }
        }

        RenderTrash();

        dlg = NewDialog()
            .SetTitle($"🗑️ سلة المحذوفات ({items.Count} طالب)")
            .SetView(scroll)
            .SetNeutralButton("إفراغ السلة", (s, e) =>
            {
                ConfirmCriticalAction("إفراغ السلة نهائياً", "هل تريد حذف جميع الطلاب في سلة المحذوفات نهائياً الآن؟", "نعم، أفرغ السلة", () =>
                {
                    _db.EmptyTrash();
                    UpdateTrashBinButton();
                    ShowToast("تم إفراغ السلة");
                });
            })
            .SetNegativeButton("إغلاق", (s, e) => { })
            .Create();

        dlg.Show();
    }

    // ============================================================
    // 3. إصدار شهادة شكر وتقدير PDF (مع معاينة WebView حية وقوالب خارجية)
    // ============================================================
    private void OpenIssueCertificateDialog(StudentRecord? preselectedStudent = null, string? preselectedSurah = null)
    {
        var (_, summary) = ComputeRangeStats(_rangeStart, _rangeEnd);
        var students = summary.OrderByDescending(x => x.Verses).ThenByDescending(x => x.Rate).ToList();
        if (students.Count == 0)
        {
            ShowToast("لا يوجد طلاب مسجلون لإصدار شهادة");
            return;
        }

        var templates = _db.GetCertificateTemplates();
        var fixedMap = AppDatabase.GetFixedFieldConfigs(_prefs);
        string defaultHalaqa = fixedMap.TryGetValue("اسم الحلقة", out var hc) && !string.IsNullOrWhiteSpace(hc.Value)
            ? hc.Value
            : (_prefs.GetString("TargetGroup", "")?.Trim() ?? "الحلقة القرآنية");
        string defaultSheikh = fixedMap.TryGetValue("شيخ الحلقة", out var sc) && !string.IsNullOrWhiteSpace(sc.Value)
            ? sc.Value : "شيخ الحلقة";

        int selectedStudentIdx = 0;
        if (preselectedStudent != null)
        {
            int idx = students.FindIndex(x => x.St.Id == preselectedStudent.Id);
            if (idx >= 0) selectedStudentIdx = idx;
        }
        int selectedTplIdx = Math.Max(0, templates.FindIndex(t => t.IsDefault));
        string[] presetRanks =
        {
            "🥇 المركز الأول",
            "🥈 المركز الثاني",
            "🥉 المركز الثالث",
            "🌟 وسام المواظبة والانضباط التام",
            "🎉 تهنئة بإتمام سورة كاملة",
            "🏅 الطالب المتميّز"
        };
        int selectedRankIdx = !string.IsNullOrWhiteSpace(preselectedSurah) ? 4 : 0;
        bool whiteBg = false;

        var scroll = new ScrollView(this);
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(12), Dp(8), Dp(12), Dp(12));

        var btnPickStudent = MakeSmallBtn("", ColTabActiveBg, ColTabActiveTxt);
        btnPickStudent.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(4) };

        var btnPickRank = MakeSmallBtn("", IsDark ? "#263238" : "#E3F2FD", IsDark ? "#90CAF9" : "#0D47A1");
        btnPickRank.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(4) };

        var btnPickTpl = MakeSmallBtn("", IsDark ? "#232736" : "#ECEFF1", ColText);
        btnPickTpl.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(4) };

        var swWhiteBg = MakeSwitch("📄 خلفية بيضاء صافية (مناسبة للطباعة الورقية)", false);

        var webPreview = new WebView(this)
        {
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Dp(215)) { TopMargin = Dp(8) }
        };
        webPreview.Settings.LoadWithOverviewMode = true;
        webPreview.Settings.UseWideViewPort = true;
        webPreview.Settings.BuiltInZoomControls = false;

        string currentRenderedHtml = "";

        CertificateData BuildData()
        {
            var stat = students[selectedStudentIdx];
            string rank = presetRanks[selectedRankIdx];
            string hStart = ArabicHelper.ToHijriFromIso(_rangeStart);
            string hEnd = ArabicHelper.ToHijriFromIso(_rangeEnd);
            string body = selectedRankIdx == 3
                ? "وذلك تقديراً لالتزامه المثالي وحضوره المتواصل دون انقطاع، وحرصه الدائم على اغتنام أوقات الحلقة، سائلين الله أن يبارك في وقته وجهده ويزيده رفعةً بالقرآن."
                : selectedRankIdx == 4
                    ? $"تهنئةً قلبية بمناسبة إتمامه تسميع سورة ({(string.IsNullOrWhiteSpace(preselectedSurah) ? "القرآن" : preselectedSurah)}) كاملةً بفضل الله وتوفيقه، سائلين المولى عز وجل أن يرزقه تمام حفظ كتابه والعمل به."
                    : "وذلك نظير اجتهاده المبارك، وتفوّقه في مقدار الحفظ والمراجعة وإتقان التلاوة خلال الفترة المحددة، سائلين الله له دوام التوفيق وأن يجعل القرآن العظيم ربيع قلبه ونور صدره.";

            return new CertificateData
            {
                StudentName = stat.St.Name,
                HalaqaName = defaultHalaqa,
                SheikhName = defaultSheikh,
                RankTitle = rank,
                BodyText = body,
                PeriodText = $"{hStart} – {hEnd}",
                VersesText = !string.IsNullOrWhiteSpace(preselectedSurah) && selectedRankIdx == 4
                    ? $"إتمام سورة ({preselectedSurah})"
                    : $"{stat.Verses} آية مسمّعة",
                AttendanceText = $"{stat.Rate}% ({stat.Present} من {stat.StudentActiveDays} يوماً)",
                HijriDate = ArabicHelper.ToHijriSlashNumeric(DateTime.Now),
                GregorianDate = DateTime.Now.ToString("yyyy/MM/dd"),
                CompletedSurah = preselectedSurah ?? "",
                WhiteBackground = whiteBg
            };
        }

        void RefreshPreview()
        {
            btnPickStudent.Text = $"👤 الطالب: {students[selectedStudentIdx].St.Name} ({students[selectedStudentIdx].Verses} آية | {students[selectedStudentIdx].Rate}%)";
            btnPickRank.Text = $"🏅 اللقب: {presetRanks[selectedRankIdx]}";
            btnPickTpl.Text = $"📜 القالب: {templates[selectedTplIdx].Name}";
            currentRenderedHtml = CertificatePdfGenerator.RenderHtml(templates[selectedTplIdx].HtmlContent, BuildData());
            webPreview.LoadDataWithBaseURL(null, currentRenderedHtml, "text/html", "UTF-8", null);
        }

        btnPickStudent.Click += (s, e) =>
        {
            string[] names = students.Select(x => $"{x.St.Name} — {x.Verses} آية ({x.Rate}%)").ToArray();
            NewDialog()
                .SetTitle("اختر الطالب")
                .SetItems(names, (d, args) => { selectedStudentIdx = args.Which; RefreshPreview(); })
                .Show();
        };

        btnPickRank.Click += (s, e) =>
        {
            NewDialog()
                .SetTitle("اختر لقب التكريم")
                .SetItems(presetRanks, (d, args) => { selectedRankIdx = args.Which; RefreshPreview(); })
                .Show();
        };

        btnPickTpl.Click += (s, e) =>
        {
            string[] tNames = templates.Select(t => t.Name).ToArray();
            NewDialog()
                .SetTitle("اختر قالب الشهادة")
                .SetItems(tNames, (d, args) => { selectedTplIdx = args.Which; RefreshPreview(); })
                .Show();
        };

        swWhiteBg.CheckedChange += (s, e) => { whiteBg = e.IsChecked; RefreshPreview(); };

        var btnExportPdf = MakeActionBtn("📤 توليد وحفظ الشهادة PDF ومشاركتها", "#1B5E20");
        var btnPrintSys = MakeActionBtn("🖨️ طباعة / حفظ عبر مدير الطباعة (أعلى دقة)", "#37474F");

        box.AddView(btnPickStudent);
        box.AddView(btnPickRank);
        box.AddView(btnPickTpl);
        box.AddView(swWhiteBg);
        box.AddView(webPreview);
        box.AddView(btnExportPdf);
        box.AddView(btnPrintSys);
        scroll.AddView(box);

        RefreshPreview();

        var dlg = NewDialog()
            .SetTitle("📜 إصدار شهادة شكر وتقدير (PDF)")
            .SetView(scroll)
            .SetNegativeButton("إغلاق", (s, e) => { try { webPreview.Destroy(); } catch { } })
            .Create();

        btnExportPdf.Click += (s, e) =>
        {
            var loading = ShowLoadingDialog("⏳ جاري توليد شهادة PDF...");
            string stName = students[selectedStudentIdx].St.Name;
            CertificatePdfGenerator.GeneratePdfFromHtml(
                this,
                currentRenderedHtml,
                stName,
                (uri, path) =>
                {
                    try { loading.Dismiss(); } catch { }
                    ShowToast($"✅ تم حفظ الشهادة PDF:\n{path}", ToastLength.Long);
                    FileExportHelper.ShareFile(this, uri, "application/pdf", $"مشاركة شهادة {stName}");
                },
                err =>
                {
                    try { loading.Dismiss(); } catch { }
                    ShowToast($"تعذر توليد الشهادة: {err}", ToastLength.Long);
                });
        };

        btnPrintSys.Click += (s, e) =>
        {
            CertificatePdfGenerator.PrintWithAndroidPrintManager(this, webPreview, students[selectedStudentIdx].St.Name);
        };

        dlg.Show();
    }

    // ============================================================
    // 4. التحضير الجماعي السريع + نقل السجل لطالب آخر
    // ============================================================
    private void OpenBulkAttendanceDialog()
    {
        var students = _db.GetAllStudents().Where(s => !s.IsFrozenOnDate(_selectedDate)).ToList();
        if (students.Count == 0) { ShowToast("لا يوجد طلاب نشطون للتحضير"); return; }

        var att = _db.GetAttendanceByDate(_selectedDate);
        var selectedIds = new HashSet<int>(students.Where(s => !att.ContainsKey(s.StudentKey)).Select(s => s.Id));
        if (selectedIds.Count == 0) selectedIds = new HashSet<int>(students.Select(s => s.Id));

        var root = new LinearLayout(this) { Orientation = Orientation.Vertical };
        root.SetPadding(Dp(14), Dp(8), Dp(14), Dp(8));

        var tvHint = new TextView(this)
        {
            Text = $"تحضير جماعي سريع ليوم {_selectedDate} (للأيام الحضورية):",
            TextSize = 12
        };
        tvHint.SetTextColor(Color.ParseColor(ColTextSub));
        root.AddView(tvHint);

        var scroll = new ScrollView(this)
        {
            LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, Dp(320))
        };
        var host = new LinearLayout(this) { Orientation = Orientation.Vertical };
        scroll.AddView(host);

        foreach (var st in students)
        {
            int sid = st.Id;
            string curSt = att.TryGetValue(st.StudentKey, out var r) ? DisplayStatusLabel(r.Status) : "غائب";
            var cb = new CheckBox(this)
            {
                Text = $"{st.Name}  ({curSt})",
                Checked = selectedIds.Contains(sid),
                TextSize = 13
            };
            cb.SetTextColor(Color.ParseColor(ColText));
            cb.CheckedChange += (s, e) =>
            {
                if (e.IsChecked) selectedIds.Add(sid);
                else selectedIds.Remove(sid);
            };
            host.AddView(cb);
        }
        root.AddView(scroll);

        NewDialog()
            .SetTitle("✅ تحضير جماعي سريع")
            .SetView(root)
            .SetPositiveButton("✅ تسجيل كحاضر", (s, e) =>
            {
                var chosen = students.Where(x => selectedIds.Contains(x.Id)).ToList();
                int n = _db.BulkMarkAttendance(chosen, _selectedDate, "حاضر");
                RefreshDailySheet();
                ShowToast($"✅ تم تسجيل {n} طالب كحاضرين");
            })
            .SetNeutralButton("🟡 تسجيل بعذر", (s, e) =>
            {
                var chosen = students.Where(x => selectedIds.Contains(x.Id)).ToList();
                int n = _db.BulkMarkAttendance(chosen, _selectedDate, "مستأذن");
                RefreshDailySheet();
                ShowToast($"🟡 تم تسجيل {n} طالب كغائبين بعذر");
            })
            .SetNegativeButton("إلغاء", (s, e) => { })
            .Show();
    }

    private void OpenTransferRecordDialog(AttendanceRecord rec, Action onDone)
    {
        var others = _db.GetAllStudents()
            .Where(s => s.StudentKey != rec.StudentKey)
            .OrderBy(s => s.Name)
            .ToList();
        if (others.Count == 0) { ShowToast("لا يوجد طلاب آخرون لنقل السجل إليهم"); return; }

        string[] names = others.Select(o => o.Name).ToArray();
        NewDialog()
            .SetTitle($"🔄 نقل سجل ({rec.StudentName}) إلى:")
            .SetItems(names, (s, args) =>
            {
                var target = others[args.Which];
                _db.TransferAttendanceRecord(rec, target);
                onDone();
                ShowToast($"✅ تم نقل السجل من ({rec.StudentName}) إلى ({target.Name})");
            })
            .SetNegativeButton("إلغاء", (s, e) => { })
            .Show();
    }

    // ============================================================
    // 5. خريطة أجزاء المصحف الـ 30 داخل ملف الطالب
    // ============================================================
    private View BuildMushafJuzGridView(List<AttendanceRecord> studentRecords)
    {
        var tasmeeTexts = studentRecords
            .Where(r => r.Status == "حاضر")
            .OrderBy(r => r.RecordDate)
            .Select(r => r.Fields.TryGetValue("التسميع", out var t) ? t : "")
            .Where(t => !string.IsNullOrWhiteSpace(t) && t != "لم يُحدد");

        var (states, doneCnt, partCnt, _, approxPages, pct) = QuranParser.ComputeMushafJuzProgress(tasmeeTexts);

        var card = new LinearLayout(this) { Orientation = Orientation.Vertical };
        card.SetPadding(Dp(10), Dp(8), Dp(10), Dp(8));
        var bg = new GradientDrawable();
        bg.SetCornerRadius(Dp(8));
        bg.SetColor(Color.ParseColor(ColCard));
        bg.SetStroke(1, Color.ParseColor(ColCardBorder));
        card.Background = bg;
        card.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { TopMargin = Dp(8) };

        var tvHead = new TextView(this)
        {
            Text = $"🗺️ خريطة الإنجاز في المصحف: {doneCnt}/30 جزء مكتمل ({pct}%) | ≈ {approxPages} وجه",
            TextSize = 12
        };
        tvHead.SetTextColor(Color.ParseColor(ColAccentTitle));
        tvHead.SetTypeface(null, TypefaceStyle.Bold);
        card.AddView(tvHead);

        for (int rowIdx = 0; rowIdx < 3; rowIdx++)
        {
            var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            row.SetPadding(0, Dp(4), 0, 0);
            for (int colIdx = 0; colIdx < 10; colIdx++)
            {
                int juzNum = rowIdx * 10 + colIdx + 1;
                int st = states[juzNum - 1];
                string cellBg = st == 2 ? (IsDark ? "#1B3322" : "#E8F5E9")
                              : st == 1 ? (IsDark ? "#332A14" : "#FFF8E1")
                              : (IsDark ? "#1E2230" : "#F1F5F9");
                string cellFg = st == 2 ? (IsDark ? "#81C784" : "#2E7D32")
                              : st == 1 ? (IsDark ? "#FFD54F" : "#F57F17")
                              : ColTextSub;

                var tvCell = new TextView(this)
                {
                    Text = juzNum.ToString(CultureInfo.InvariantCulture),
                    TextSize = 10,
                    Gravity = GravityFlags.Center,
                    LayoutParameters = new LinearLayout.LayoutParams(0, Dp(24), 1f) { LeftMargin = Dp(1), RightMargin = Dp(1) }
                };
                tvCell.SetTextColor(Color.ParseColor(cellFg));
                tvCell.SetTypeface(null, TypefaceStyle.Bold);
                var cBg = new GradientDrawable();
                cBg.SetCornerRadius(Dp(4));
                cBg.SetColor(Color.ParseColor(cellBg));
                cBg.SetStroke(1, Color.ParseColor(st > 0 ? cellFg : ColCardBorder));
                tvCell.Background = cBg;
                row.AddView(tvCell);
            }
            card.AddView(row);
        }

        var tvLegend = new TextView(this)
        {
            Text = $"🟢 مكتمل ({doneCnt})   🟡 جارٍ ({partCnt})   ⬜ لم يبدأ ({30 - doneCnt - partCnt})",
            TextSize = 10
        };
        tvLegend.SetTextColor(Color.ParseColor(ColTextSub));
        tvLegend.SetPadding(0, Dp(4), 0, 0);
        card.AddView(tvLegend);

        return card;
    }

    // ============================================================
    // 6. اختيار نموذج البطاقة الجاهز (حضور مزخرف / استئذان)
    // ============================================================
    private string RenderBlankCardTemplate(string rawTemplate)
    {
        DateTime dt = DateTime.TryParseExact(_selectedDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed : DateTime.Now;

        string outTxt = rawTemplate
            .Replace("{اليوم}", ArabicHelper.GetArabicDayName(dt))
            .Replace("{التاريخ_الميلادي}", $"{dt:dd / MM / yyyy} م")
            .Replace("{التاريخ_الهجري}", ArabicHelper.ToHijriSlashNumeric(dt))
            .Replace("{التاريخ_الهجري_نص}", ArabicHelper.ToHijriFull(dt));

        var fixedMap = AppDatabase.GetFixedFieldConfigs(_prefs);
        foreach (var kv in fixedMap)
        {
            if (!string.IsNullOrWhiteSpace(kv.Value.Value))
                outTxt = outTxt.Replace($"{{{kv.Key}}}", kv.Value.Value);
        }
        string grpFallback = _prefs.GetString("TargetGroup", "")?.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(grpFallback))
            outTxt = outTxt.Replace("{اسم الحلقة}", grpFallback);

        return outTxt.TrimEnd();
    }

    private void OpenChooseBlankCardTemplateDialog()
    {
        string[] choices =
        {
            "✅ نموذج بطاقة الحضور والإنجاز (المزخرف)",
            "🟡 نموذج بطاقة الاستئذان"
        };

        NewDialog()
            .SetTitle("📋 اختر نموذج البطاقة الجاهز")
            .SetItems(choices, (s, args) =>
            {
                string raw = args.Which == 0
                    ? (_prefs.GetString("TemplateAttendanceCard", AppDatabase.DefaultAttendanceCardTemplate) ?? AppDatabase.DefaultAttendanceCardTemplate)
                    : (_prefs.GetString("TemplateExcuseCard", AppDatabase.DefaultExcuseCardTemplate) ?? AppDatabase.DefaultExcuseCardTemplate);
                string tpl = RenderBlankCardTemplate(raw);

                var clip = GetSystemService(ClipboardService) as Android.Content.ClipboardManager;
                if (clip != null)
                    clip.PrimaryClip = ClipData.NewPlainText("BlankCardTemplate", tpl);

                NewDialog()
                    .SetTitle(args.Which == 0 ? "✅ تم نسخ نموذج بطاقة الحضور" : "🟡 تم نسخ نموذج الاستئذان")
                    .SetMessage(tpl)
                    .SetPositiveButton("📤 مشاركة للواتساب", (d2, e2) =>
                    {
                        var sendIntent = new Intent(Intent.ActionSend);
                        sendIntent.SetType("text/plain");
                        sendIntent.PutExtra(Intent.ExtraText, tpl);
                        StartActivity(Intent.CreateChooser(sendIntent, "مشاركة نموذج البطاقة"));
                    })
                    .SetNegativeButton("إغلاق", (d2, e2) => { })
                    .Show();
            })
            .SetNegativeButton("إلغاء", (s, e) => { })
            .Show();
    }

    // ============================================================
    // 7. اختيار وقت التذكير اليومي للمشرف + نافذة إعدادات الطباعة في التقارير
    // ============================================================
    private void OpenDailyReminderTimeDialog()
    {
        int curH = Math.Clamp(_prefs.GetInt("DailyReminderHour", 21), 0, 23);
        int curM = Math.Clamp(_prefs.GetInt("DailyReminderMinute", 30), 0, 59);
        new TimePickerDialog(this, (s, args) =>
        {
            _prefs.Edit()?
                .PutInt("DailyReminderHour", args.HourOfDay)?
                .PutInt("DailyReminderMinute", args.Minute)?
                .Apply();
            DailyReminderReceiver.ScheduleIfEnabled(this);
            if (_btnReminderTime != null)
                _btnReminderTime.Text = $"⏰ وقت التذكير اليومي: {args.HourOfDay:D2}:{args.Minute:D2}";
            ShowToast($"✅ تم ضبط التذكير اليومي الساعة {args.HourOfDay:D2}:{args.Minute:D2}");
        }, curH, curM, true).Show();
    }

    private void OpenPrintableOptionsDialog()
    {
        var box = new LinearLayout(this) { Orientation = Orientation.Vertical };
        box.SetPadding(Dp(14), Dp(10), Dp(14), Dp(14));

        var btnPickPrintable = MakeActionBtn("☑️ تحديد الأقسام التي تُطبع في الواتساب وExcel وPDF", "#37474F");
        btnPickPrintable.Click += (s, e) => OpenSelectPrintableFieldsDialog();
        box.AddView(btnPickPrintable);

        var swHeaderFixed = MakeSwitch(
            "وضع الأقسام ذات القيمة الثابتة في ترويسة التقرير بدل تكرارها في كل صف",
            AppDatabase.ShouldPrintFixedFieldsInHeaderOnly(_prefs));
        swHeaderFixed.CheckedChange += (s, e) =>
            _prefs.Edit()?.PutBoolean("PrintFixedFieldsInHeaderOnly", e.IsChecked)?.Apply();
        box.AddView(swHeaderFixed);

        NewDialog()
            .SetTitle("⚙️ الأقسام المطبوعة وترويسة التقرير")
            .SetView(box)
            .SetNegativeButton("إغلاق", (s, e) => { })
            .Show();
    }

    // ============================================================
    // 8. بناء شبكة الإجازات الأسبوعية مع تاريخ بدء السريان لكل يوم
    // ============================================================
    private void RenderWeeklyHolidaysList()
    {
        if (_weeklyDaysContainer == null) return;
        _weeklyDaysContainer.RemoveAllViews();

        var currentOff = AppDatabase.GetOffDays(_prefs);
        var startDates = AppDatabase.GetOffDayStartDates(_prefs);
        int[] dayOrder = { 6, 0, 1, 2, 3, 4, 5 };

        foreach (int dow in dayOrder)
        {
            int capturedDow = dow;
            bool isChecked = currentOff.Contains(dow);

            var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            row.SetGravity(GravityFlags.CenterVertical);
            row.SetPadding(Dp(6), Dp(2), Dp(6), Dp(2));
            var rBg = new GradientDrawable();
            rBg.SetCornerRadius(Dp(8));
            rBg.SetColor(Color.ParseColor(IsDark ? "#1E2230" : "#F8FAFC"));
            rBg.SetStroke(1, Color.ParseColor(ColCardBorder));
            row.Background = rBg;
            row.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) { BottomMargin = Dp(5) };

            var cb = new CheckBox(this)
            {
                Text = ArabicHelper.GetArabicDayName(dow),
                Checked = isChecked,
                LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f)
            };
            cb.SetTextColor(Color.ParseColor(ColText));
            cb.CheckedChange += (s, e) =>
            {
                AppDatabase.SetOffDayEnabled(_prefs, capturedDow, e.IsChecked);
                RenderWeeklyHolidaysList();
                ShowToast(e.IsChecked
                    ? $"📅 فُعّلت إجازة ({ArabicHelper.GetArabicDayName(capturedDow)}) بدءاً من اليوم دون التأثير على الماضي"
                    : $"تم إلغاء إجازة ({ArabicHelper.GetArabicDayName(capturedDow)})");
            };
            row.AddView(cb);

            if (isChecked)
            {
                startDates.TryGetValue(dow, out var fromIso);
                string label = string.IsNullOrWhiteSpace(fromIso) ? "كل الأسابيع" : $"من {fromIso}";
                var btnFrom = MakeSmallBtn($"📅 {label}", ColTabActiveBg, ColTabActiveTxt);
                btnFrom.SetPadding(Dp(8), Dp(4), Dp(8), Dp(4));
                btnFrom.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent);
                btnFrom.Click += (s, e) =>
                {
                    string[] opts =
                    {
                        "📅 اختيار تاريخ بدء سريان محدد",
                        "♾️ تطبيقها على كل الأسابيع (بما في ذلك الماضي)"
                    };
                    NewDialog()
                        .SetTitle($"بداية سريان إجازة ({ArabicHelper.GetArabicDayName(capturedDow)})")
                        .SetItems(opts, (d2, args2) =>
                        {
                            if (args2.Which == 0)
                            {
                                string init = string.IsNullOrWhiteSpace(fromIso) ? DateTime.Now.ToString("yyyy-MM-dd") : fromIso;
                                ShowDatePicker(init, picked =>
                                {
                                    AppDatabase.SetOffDayStartDate(_prefs, capturedDow, picked);
                                    RenderWeeklyHolidaysList();
                                    ShowToast($"✅ ستسري إجازة ({ArabicHelper.GetArabicDayName(capturedDow)}) بدءاً من {picked}");
                                });
                            }
                            else
                            {
                                AppDatabase.SetOffDayStartDate(_prefs, capturedDow, "");
                                RenderWeeklyHolidaysList();
                                ShowToast("✅ تم تطبيق الإجازة على كل الأسابيع");
                            }
                        })
                        .SetNegativeButton("إلغاء", (d2, args2) => { })
                        .Show();
                };
                row.AddView(btnFrom);
            }

            _weeklyDaysContainer.AddView(row);
        }
    }
}
