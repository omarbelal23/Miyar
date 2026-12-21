# The two printables — structure taken from the lab's own workbooks

Sources (his files, in /downloads):
- `حصرأجهزة المصنع معمل الضغوط 2027-ea954be5-e5dc3f62.xlsx` → form ن/202/52
- `خطة المعايرة مجمع المصنع معمل الضغوط 2027-b3c845ab-1f0bc63e.xlsx` → form ن/200/52

Both are A4 landscape, 19 devices per page, one device on two rows, the same header block on every
page and the same footer block on every page. Column order below is the lab's, left to right as the
sheet stores it; the printed page is right-to-left.

## ن/202/52 — سجل حصر معدات (Appendix 3-3, procedure ACFQP-52-01)

Page header, three lines:
1. `ACFQP-52-01   إجراء رقم   Appendix 3-3`
2. `سجل حصر معدات نموذج رقم ( ن /202/52 )`
3. `التاريخ :` + issue date + `الإدارة العامة للمعامل / معمل الضغوط`

Column header, three stacked lines (bilingual):

| col | line 1 | line 2 | line 3 |
| --- | --- | --- | --- |
| A | NO | | |
| B | Item Description | | أسم الجهاز |
| C | Code | كود | الجهاز |
| D | P.N | | الموديل |
| E | S.N | رقم | المسلسل |
| F | Range | | المدى |
| G | اسم الشخص/الادارة | User | المسئول |
| H | Cal | Interval | مدة المعايرة |
| I | CalCal.Due date | تاريخ انتهاء | المعايرة |
| J | الإدارة | / | المركز |
| K | الاسبوع | / | الشهر |
| L | Acceptance | Criteria | معايير القبول |
| N | Remarks | ملاحظات | resolution |

Device block, two rows per device:
- row 1: number, item description (e.g. `الإدارة العامة للمعامل معمل التسليح`), code (`AR/P:01`),
  P.N, S.N, range (`0 : 10`), user, cal interval (12), due date, centre, month, acceptance (`% FS`)
- row 2: item description continues (`عداد ضغط مركز :`), unit (`MPa`), `سجل : 86530`, `month`

Page footer, five lines, on every page:
1. `الإعداد : مهندس` · `المر اجعه : مدير إدارة المعايره` · `الأعتماد : مدير عام المعامل`
2. `الأسم : مهندسة / ولاء محمد محمد` · `الأسم : مهندسة / سماح عبد الرازق يوسف` · `الأسم : مهندس / سامح صلاح ثابت`
3. `التوقيع : /` under each of the three
4. (blank)
5. `Page ( n / N )` · issue date · `Rev# ( 0 )` · `Issue ( 5 )` · `N/52/202`

## ن/200/52 — خطة المعايرة والصيانة السنوية (Appendix 3-1, procedure ACFQP-52-01)

Page header, four lines:
1. `ACFQP-52-01   إجراء رقم   Appendix 3-1`
2. `خطة المعايرة والصيانه السنوية نموذج رقم ( ن /200/52 )`
3. `CALIBRATION & MAINTAINANCE PLAN FOR YEAR ( 2027 )`
4. `Cal Area :  Pressure lab`

Column header:
`NO | no | Item Description | Code | P.N | S.N | Range | User | Cal Interval | Date | 1 … 12`

Device block, two rows per device: the `Plan` row and the `Exe.` row, each with the twelve month
columns; the first nine columns are filled on the Plan row and the Exe. row carries the month marks.

Page footer, same three signature blocks in the reverse order
(`الأعتماد` · `المر اجعه` · `الإعداد`), same names, then
`N/52/200` · `Issue ( 5 )` · `Rev# ( 0 )` · issue date. Page numbering as above.

## Rules for the renderer
- 19 devices per page. 450 devices → 23 full pages of 19 (437) plus a last page of 13.
- Header and footer repeat on every page; no device block is split across a page break.
- Arabic must shape correctly and the page reads right to left; the Latin column names stay Latin.
- Data comes from the live database, never from a template with blanks.
