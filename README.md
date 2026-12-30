<div dir="rtl">

# الردود التلقائية · Auto Reply Typer

لوحة جانبية لويندوز تُدرج ردودك الجاهزة، بالعربية والإنجليزية، في أي برنامج بضغطة واحدة.

</div>

<p align="center">
  <img src="docs/images/panel-light.png" width="256" alt="اللوحة بالمظهر الفاتح">
  <img src="docs/images/panel-dark.png" width="256" alt="اللوحة بالمظهر الداكن">
</p>

<div dir="rtl">

## المزايا

- **إدراج كامل ودقيق:** يظهر الرد دفعة واحدة برموزه وأسطره، ولا يُرسل تلقائيًا، ثم يعود ما كان في الحافظة.
- **حقول متغيرة:** اكتب `[اسم العميل]` داخل الرد، ولو ملتصقًا بما قبله مثل `لـ[اسم العميل]`، فيسألك البرنامج عن القيمة قبل الإدراج.
- **بحث ومفضلة:** زر النجمة يعرض المفضلة وحدها، والبحث لا يفرّق بين (أ، إ، ا) ولا بين (ة، ه) ولا بين (١٢٣، 123).
- **إدارة كاملة:** إضافة وتعديل وترتيب، وحذف يمكن التراجع عنه خلال 7 ثوانٍ.
- **على ذوقك:** يمين أو يسار، فاتح أو داكن، وعنوان اللوحة قابل للتغيير.

## التشغيل

**[حمّل آخر إصدار](https://github.com/Ammar-Banna/Auto-Reply-Typer/releases/latest)**، ثم ضع `AutoReplyTyper.exe` في أي مجلد وشغّله. لا يحتاج إلى تثبيت، ويعمل على ويندوز 10 و11 (‏64 بت).

**لديك النسخة القديمة؟** ضع الملف الجديد بجانب مجلد `data` القديم قبل أول تشغيل، وستُستورد ردودك تلقائيًا. ويمكنك لاحقًا استيراد ملفات XML من الإعدادات.

قد يحذرك ويندوز عند أول تشغيل لأن الملف غير موقّع رقميًا: اختر «مزيد من المعلومات» ثم «تشغيل على أي حال».

## الاختصارات

| الاختصار | الوظيفة |
|---|---|
| `Ctrl+Alt+Space` | إظهار اللوحة أو إخفاؤها (يمكن تغييره) |
| `Enter` في البحث | إدراج أول نتيجة |
| `Ctrl+N` / `Ctrl+F` | رد جديد / البحث |
| `F2` / `Del` / `Ctrl+Z` | تعديل / حذف / تراجع |
| `Ctrl+C` / `Ctrl+D` | نسخ الرد / إضافته إلى المفضلة أو إزالته |
| `Shift+F10` | خيارات الرد |
| `Alt+↑` / `Alt+↓` | ترتيب الردود |

## بياناتك

تُحفظ على جهازك فقط في `%APPDATA%\AutoReplyTyper`، مع نسخة احتياطية تلقائية. لا يتصل البرنامج بالإنترنت. ولحفظها في مجلد آخر (على فلاش مثلًا) شغّله هكذا: `AutoReplyTyper.exe --data "E:\ردودي"`.

**حد معروف:** لا يستطيع البرنامج الكتابة في نافذة تعمل «كمسؤول» إلا إذا شغّلته كمسؤول أيضًا، فينسخ الرد لتلصقه بنفسك.

## الترخيص

المشروع مرخّص برخصة [MIT](LICENSE): يحق لأي شخص استخدامه وتعديله ونشره، بشرط إبقاء إشعار الحقوق.

</div>

---

## English

A Windows side panel that inserts ready-made Arabic and English replies into any program with one click.
Replies are pasted whole, so symbols and line breaks arrive intact, nothing is sent for you, and your
clipboard is restored afterwards. Your data stays in `%APPDATA%\AutoReplyTyper`.

**[Download the latest release](https://github.com/Ammar-Banna/Auto-Reply-Typer/releases/latest)**. To move from version 1, put the new `AutoReplyTyper.exe` beside the old `data` folder before the first run.

### Development

Requires the .NET 10 SDK. The core library and its tests also run on Linux and macOS.

```sh
dotnet test tests/AutoReplyTyper.Core.Tests
dotnet publish src/AutoReplyTyper -p:PublishProfile=Portable   # artifacts/AutoReplyTyper.exe
```

| Path | Contents |
|---|---|
| `src/AutoReplyTyper.Core` | Replies, search, placeholders, storage, import |
| `src/AutoReplyTyper` | The WPF panel, dialogs and Windows integration |
| `tests/smoke` | End-to-end insertion check that CI runs on Windows |

Pushing a tag such as `v2.2.0`, or creating a release on GitHub, builds the `.exe` and attaches it to the release.

### License

[MIT](LICENSE). The bundled IBM Plex Sans Arabic font is licensed separately under the [SIL Open Font License](src/AutoReplyTyper/Resources/Fonts/OFL.txt).
