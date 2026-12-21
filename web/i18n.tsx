import React, { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import { setRequestLanguage, type Lang } from './client';

/**
 * Arabic first: the product's own voice is Arabic, and English is a switch, not the default.
 * Every string lives here as [Arabic, English] so a missing translation is a type error, and
 * the same choice is sent as Accept-Language so the API's messages match the interface.
 */
const messages = {
  'app.name': ['معيار', 'Miyar'],
  'app.tagline': ['نظام إدارة المعايرة والفحص', 'Calibration and inspection management'],

  'nav.dashboard': ['المتابعة', 'Overview'],
  'nav.equipment': ['الأجهزة', 'Equipment'],
  'nav.departments': ['الأقسام', 'Departments'],
  'nav.users': ['المستخدمون', 'Users'],
  'nav.account': ['حسابي', 'My account'],

  'settings.title': ['إعدادات البريد', 'Mail settings'],
  'settings.lead': [
    'بيانات خادم البريد التي ترسل منها تنبيهات المعايرة. تُحفظ كلمة المرور مشفّرة ولا تظهر مرة أخرى.',
    'The mail server Miyar sends calibration alerts from. The password is stored encrypted and never shown again.'
  ],
  'settings.connection': ['خادم البريد', 'Mail server'],
  'settings.host': ['الخادم', 'Host'],
  'settings.hostHint': ['مثال: smtp.gmail.com', 'For example smtp.gmail.com'],
  'settings.port': ['المنفذ', 'Port'],
  'settings.security': ['التشفير', 'Encryption'],
  'settings.security.none': ['بدون', 'None'],
  'settings.security.starttls': ['STARTTLS (587)', 'STARTTLS (587)'],
  'settings.security.ssl': ['SSL (465)', 'SSL (465)'],
  'settings.userName': ['اسم المستخدم', 'Username'],
  'settings.password': ['كلمة المرور', 'Password'],
  'settings.passwordSaved': ['محفوظة — اتركه فارغًا للإبقاء عليها', 'Saved - leave blank to keep it'],
  'settings.passwordEmpty': ['لم تُحفظ بعد', 'Not saved yet'],
  'settings.sender': ['المرسل', 'Sender'],
  'settings.fromAddress': ['عنوان المرسل', 'From address'],
  'settings.fromName': ['اسم المرسل', 'From name'],
  'settings.enabled': ['تشغيل تنبيهات البريد', 'Send email alerts'],
  'settings.enabledHint': [
    'عند الإيقاف تبقى التنبيهات داخل التطبيق فقط.',
    'When off, alerts stay in the app only.'
  ],
  'settings.save': ['حفظ الإعدادات', 'Save settings'],
  'settings.saved': ['حُفظت الإعدادات.', 'Settings saved.'],
  'settings.test': ['إرسال رسالة تجريبية', 'Send a test message'],
  'settings.testLead': [
    'تُرسل رسالة حقيقية بالبيانات المحفوظة. إن وصلت، فالتنبيهات ستصل أيضًا.',
    'Sends a real message with the saved settings. If it arrives, alerts will too.'
  ],
  'settings.testTo': ['إلى', 'To'],
  'settings.testToHint': ['اتركه فارغًا للإرسال إلى عنوان المرسل', 'Leave empty to send to the from address'],
  'settings.testSend': ['إرسال', 'Send'],
  'settings.testSent': ['أُرسلت الرسالة إلى {to}.', 'Test message sent to {to}.'],
  'settings.gmailTitle': ['حساب Gmail؟', 'Using Gmail?'],
  'settings.gmailBody': [
    'كلمة مرور Gmail العادية لا تعمل مع البريد. أنشئ «كلمة مرور التطبيقات» من myaccount.google.com/apppasswords بعد تشغيل التحقق بخطوتين، وضعها هنا.',
    'Gmail will not accept the normal account password. Create an app password at myaccount.google.com/apppasswords (2-step verification must be on) and put it here.'
  ],
  'settings.updated': ['آخر تحديث', 'Last updated'],
  'settings.never': ['لم يُضبط بعد', 'Not configured yet'],

  'action.logout': ['خروج', 'Sign out'],
  'action.login': ['دخول', 'Sign in'],
  'action.cancel': ['إلغاء', 'Cancel'],
  'action.save': ['حفظ', 'Save'],
  'action.create': ['إضافة', 'Create'],
  'action.edit': ['تعديل', 'Edit'],
  'action.delete': ['حذف', 'Delete'],
  'action.deactivate': ['إيقاف', 'Deactivate'],
  'action.search': ['بحث', 'Search'],
  'action.clear': ['مسح', 'Clear'],
  'action.retry': ['إعادة المحاولة', 'Try again'],
  'action.back': ['رجوع', 'Back'],
  'action.next': ['التالي', 'Next'],
  'action.prev': ['السابق', 'Previous'],
  'action.copy': ['نسخ الرابط', 'Copy link'],
  'action.copied': ['تم النسخ', 'Copied'],
  'action.open': ['فتح', 'Open'],
  'action.upload': ['رفع صورة', 'Upload photo'],
  'action.resetPassword': ['تعيين كلمة مرور', 'Set password'],
  'action.changePassword': ['تغيير كلمة المرور', 'Change password'],
  'action.close': ['إغلاق', 'Close'],
  'action.refresh': ['تحديث', 'Refresh'],

  'login.pitch': ['معمل لا يضيع فيه جهاز، ولا تنتهي فيه شهادة بلا تنبيه.', 'A lab where no device goes missing and no certificate lapses unnoticed.'],
  'login.pitchBody': ['معيار يمسك دورة المعايرة كاملة: الجهاز، الفحص، الشهادة، تاريخ الاستحقاق، وأثر كل تعديل باسم صاحبه.', 'Miyar holds the whole calibration cycle: the device, the inspection, the certificate, the due date, and every change with the name behind it.'],
  'login.fact1': ['شهادة', 'Certificate'],
  'login.fact1Label': ['برقم متسلسل لا يتكرر', 'numbered, never reused'],
  'login.fact2': ['تنبيه', 'Alert'],
  'login.fact2Label': ['قبل الاستحقاق، لا بعده', 'before the due date, not after'],
  'login.fact3': ['أثر', 'Trace'],
  'login.fact3Label': ['لكل تعديل، باسم صاحبه ووقته', 'each edit, with who and when'],
  'login.title': ['دخول المسؤولين', 'Administrator sign-in'],
  'login.lead': ['هذه الشاشة للمسؤولين. حسابات المهندسين والفنيين تُنشأ من داخل النظام، لا من هنا.', 'This screen is for administrators. Engineer and technician accounts are created inside Miyar, not here.'],
  'login.email': ['البريد الإلكتروني', 'Email'],
  'login.username': ['اسم المستخدم', 'Username'],
  'login.password': ['كلمة المرور', 'Password'],
  'login.demo': ['حساب تجريبي', 'Demo account'],
  'login.demoNote': ['للاستعراض فقط.', 'For a look around only.'],
  'login.useDemo': ['استخدام الحساب التجريبي', 'Use this account'],

  'nav.inspections': ['الفحوصات', 'Inspections'],
  'nav.faults': ['الأعطال', 'Faults'],
  'nav.alerts': ['التنبيهات', 'Alerts'],
  'alerts.title': ['ما يحتاج إجراء', 'What needs action'],
  'alerts.lead': ['{n} بندًا ينتظر اليوم: شهادات منتهية، وأعطال مفتوحة، وأجهزة تستحق قريبًا.', '{n} items waiting today: lapsed certificates, open faults and devices due soon.'],
  'alerts.lead.one': ['بند واحد ينتظر اليوم: ', 'One item is waiting today: '],
  'alerts.lead.two': ['بندان ينتظران اليوم: ', 'Two items are waiting today: '],
  'alerts.lead.few': ['{n} بنود تنتظر اليوم: ', '{n} items are waiting today: '],
  'alerts.lead.many': ['{n} بندًا ينتظر اليوم: ', '{n} items are waiting today: '],
  'alerts.cat.overdue': ['شهادات منتهية', 'lapsed certificates'],
  'alerts.cat.faults': ['أعطال مفتوحة', 'open faults'],
  'alerts.cat.dueSoon': ['أجهزة تستحق قريبًا', 'devices due soon'],
  'alerts.cat.outOfService': ['أجهزة خارج الخدمة', 'devices out of service'],
  'alerts.clear': ['لا شيء ينتظر اليوم.', 'Nothing is waiting today.'],
  'alerts.clearTitle': ['المعمل تحت السيطرة', 'The lab is in hand'],
  'alerts.clearHint': ['كل شهادة سارية، ولا عطل مفتوح. أي جهاز يقترب استحقاقه سيظهر هنا.', 'Every certificate is valid and no fault is open. A device will appear here as its due date approaches.'],
  'alerts.overdue': ['متأخر عن المعايرة ({n})', 'Overdue ({n})'],
  'alerts.faults': ['أعطال مفتوحة ({n})', 'Open faults ({n})'],
  'alerts.dueSoon': ['تستحق قريبًا ({n})', 'Due soon ({n})'],
  'alerts.outOfService': ['خارج الخدمة ({n})', 'Out of service ({n})'],
  'period.title': ['فترة', 'A period'],
  'period.lead': ['اختر شهرًا أو أي مدى، واقرأ النصفين معًا: ما حدث فيه، وما كان يجب أن يحدث.', 'Pick a month or any range, and read both halves together: what happened in it, and what was supposed to.'],
  'period.thisMonth': ['هذا الشهر', 'This month'],
  'period.lastMonth': ['الشهر الماضي', 'Last month'],
  'period.nextMonth': ['الشهر القادم', 'Next month'],
  'period.nextTwo': ['الشهران القادمان', 'Next two months'],
  'period.from': ['من', 'From'],
  'period.to': ['إلى', 'To'],
  'period.done': ['ما حدث', 'What happened'],
  'period.due': ['ما كان يجب أن يحدث', 'What was supposed to happen'],
  'period.doneCount': ['شهادة مسجّلة', 'certificates recorded'],
  'period.passedFailed': ['{p} ناجحة، {f} راسبة', '{p} passed, {f} failed'],
  'period.devices': ['أجهزة سُجّلت معايرتها', 'devices with a calibration recorded'],
  'period.who': ['من عملها', 'Who did them'],
  'period.nobody': ['لا أحد سجّل شيئًا في هذه الفترة.', 'Nobody recorded anything in this period.'],
  'period.dueCount': ['استحقاق داخل الفترة', 'fell due in the period'],
  'period.dueDone': ['منها ما سُجّل', 'of them recorded'],
  'period.dueMissed': ['منها بلا تسجيل', 'of them with nothing recorded'],
  'period.carried': ['متأخر من قبل الفترة', 'Already late when the period began'],
  'period.doneList': ['الأجهزة التي سُجّلت', 'Devices recorded'],
  'period.noDone': ['لا جهاز سُجّل في هذه الفترة.', 'No device was recorded in this period.'],
  'period.pass': ['ناجح', 'passed'],
  'period.fail': ['راسب', 'failed'],
  'period.moreInWorkbook': ['و{n} غيرها، القائمة كاملة في ملف Excel.', 'and {n} more, the full list is in the workbook.'],
  'period.missedList': ['استحق ولم يُسجّل', 'Came due, nothing recorded'],
  'period.noMissed': ['لا شيء استحق ولم يُسجّل في هذه الفترة.', 'Nothing came due without a record in this period.'],
  'period.exportPdf': ['تنزيل PDF للطباعة', 'Download a print PDF'],
  'period.exportPdfSub': ['نصفان، واسم المعمل، والفترة في الأعلى', 'Two halves, the lab name, the period at the top'],
  'period.pdfPages': ['{n} صفحة عند الطباعة', '{n} page(s) when printed'],
  'period.exportExcel': ['تنزيل Excel', 'Download Excel'],
  'period.exportExcelSub': ['ورقة للفترة، وورقة لما حدث، وورقة لما كان يجب', 'A sheet for the period, one for what happened, one for what was due'],
  'period.exportSame': ['الملف يُبنى من نفس الأرقام التي على الشاشة، لا يُحسب مرة أخرى.', 'The file is built from the same figures the screen shows, not recomputed.'],
  'period.rule': ['الاستحقاق يعني: تاريخ استحقاق الجهاز داخل الفترة. لجهاز مضت فترته، يُحسب تاريخ الاستحقاق الذي كان ساريًا وقتها بالرجوع من تاريخه الحالي بمدة معايرته. الجهاز المتأخر قبل بداية الفترة يُذكر وحده ولا يُحسب استحقاقًا داخلها.', 'Due means: the device’s due date falls inside the period. For a period already past, the due date that was in force then is recovered by walking back from today by the device’s own interval. A device already late when the period began is stated on its own and not counted as due inside it.'],
  'period.missedRule': ['"بلا تسجيل" تعني: استحق داخل الفترة، ولا توجد له معايرة مسجّلة داخل الفترة نفسها.', '"Nothing recorded" means: due inside the period, with no inspection of it recorded inside that same period.'],
  'period.reconcile': ['مجموع الشهادات في هذه الفترة يُطابق ما يقوله تقرير السنة أعلاه عن أشهرها، لأن الرقمين من نفس السجلات.', 'The certificates in this period match what the year report above says for its months, because both read the same records.'],
  'reports.title': ['التقارير', 'Reports'],
  'reports.lead': ['حاصل السنة: ما وُقّع، وكيف خرج، وأين يقف المعمل الآن. والورق الذي يحتاجه المعمل جاهز هنا.', 'The year so far: what was signed, how it came out, and where the lab stands now. The paper the lab needs is here too.'],
  'reports.year': ['السنة', 'Year'],
  'reports.paper': ['الورق', 'Paper'],
  'reports.paperLead': ['نموذجا المعمل الرسميان، مطبوعان من السجل نفسه لا من نموذج فارغ.', 'The lab’s two official forms, printed from the register itself, never from a blank template.'],
  'reports.formRegister': ['سجل حصر المعدات', 'Equipment register'],
  'reports.formRegisterSub': ['نموذج ن/202/52', 'Form N/202/52'],
  'reports.formPlan': ['خطة المعايرة والصيانة', 'Calibration & maintenance plan'],
  'reports.formPlanSub': ['نموذج ن/200/52', 'Form N/200/52'],
  'reports.issued': ['شهادات صادرة', 'Certificates issued'],
  'reports.vsLastYear': ['العام الماضي {n}', '{n} last year'],
  'reports.passRate': ['نسبة النجاح', 'Pass rate'],
  'reports.passedFailed': ['{p} ناجحة، {f} راسبة', '{p} passed, {f} failed'],
  'reports.calibratedDevices': ['أجهزة سُجّلت معايرتها هذه السنة', 'Devices calibrated this year'],
  'reports.ofDevices': ['من {n} جهازًا في السجل', 'of {n} on the register'],
  'reports.compliance': ['نسبة السريان', 'In calibration'],
  'reports.complianceNote': ['{o} متأخر، {s} خارج الخدمة', '{o} overdue, {s} out of service'],
  'reports.byMonth': ['الشهادات شهرًا بشهر', 'Certificates, month by month'],
  'reports.noWork': ['لا شهادات في هذا الشهر', 'No certificates this month'],
  'reports.phoneChartNote': ['الأشهر الباقية ({n}) بلا شهادات، ولذلك لا تظهر هنا.', 'The other {n} months had no certificates, so they are not listed.'],
  'reports.monthNote': ['الشهر هو شهر المعمل: شهادة وُقّعت بعد منتصف الليل في القاهرة تُحسب على ذلك اليوم.', 'Months are the lab’s months: a certificate signed after midnight in Cairo counts on that day.'],
  'reports.byDepartment': ['الأقسام', 'By department'],
  'reports.department': ['القسم', 'Department'],
  'reports.devicesShort': ['أجهزة', 'Devices'],
  'reports.issuedShort': ['صادرة', 'Issued'],
  'reports.failedShort': ['راسبة', 'Failed'],
  'reports.complianceShort': ['سريان', 'Valid'],
  'reports.emptyDepartments': ['لا أقسام بعد', 'No departments yet'],
  'reports.failing': ['أجهزة تكرر رسوبها', 'Devices that kept failing'],
  'reports.failingEmpty': ['لا جهاز تكرر رسوبه', 'Nothing failed twice'],
  'reports.failingEmptyHint': ['رسوب واحد يوم سيئ، وليس نمطًا. أي جهاز يرسل مرتين هذه السنة سيظهر هنا.', 'One failure is a bad day, not a pattern. A device that fails twice this year appears here.'],
  'reports.failures': ['{n} مرات', '{n} times'],
  'reports.failingRule': ['القاعدة: جهاز رسوبُه مرتان أو أكثر داخل السنة المختارة. الرسوب الواحد لا يُحسب نمطًا.', 'The rule: a device with two or more failed inspections inside the chosen year. One failure is not a pattern.'],
  'reports.generated': ['حُسبت هذه الأرقام من نفس السجل الذي يقرأه عرض المتابعة، فلا يختلف التقرير عن الشاشة.', 'These figures are computed from the same register the overview reads, so the report cannot disagree with it.'],
  'data.title': ['البيانات', 'Data'],
  'data.lead': ['إدخال سجل الأجهزة، والنسخ الاحتياطي. الأمران كانا يحتاجان مبرمجًا، ولا يحتاجانه الآن.', 'Loading the register, and keeping a copy of it. Both used to need a developer. Neither does now.'],
  'data.importTitle': ['استيراد سجل الأجهزة', 'Import the equipment register'],
  'data.importLead': ['ملف السجل كما يخرج من الإدارة (CSV). لا يُخترع شيء: ما في الملف يدخل كما هو، والسطور التي لا تُقرأ تُعدّ وتُذكر.', 'The register export as it comes out of the administration (CSV). Nothing is invented: what is in the file goes in as it is, and rows that cannot be read are counted and named.'],
  'data.chooseFile': ['اختر ملف السجل', 'Choose the register file'],
  'data.chooseFileSub': ['CSV فقط، ويُقرأ كما هو من الإدارة', 'CSV only, read exactly as the administration exports it'],
  'data.importing': ['يُقرأ الملف…', 'Reading the file…'],
  'data.rowsRead': ['سطرًا مقروءًا', 'rows read'],
  'data.created': ['جهازًا جديدًا', 'devices added'],
  'data.updated': ['جهازًا محدَّثًا', 'devices updated'],
  'data.skipped': ['سطرًا متجاوَزًا', 'rows skipped'],
  'data.departments': ['قسمًا', 'departments'],
  'data.warningsNote': ['{n} ملاحظة على الملف. أولها:', '{n} notes on the file. The first:'],
  'data.noWarnings': ['لا ملاحظات: كل سطر قُرئ.', 'No notes: every row was read.'],
  'data.backupTitle': ['النسخ الاحتياطي', 'Backups'],
  'data.backupLead': ['نسخة كاملة من السجل، تُؤخذ بيدك قبل أي تغيير كبير، وتُعاد إن احتجت.', 'A full copy of the register, taken by hand before a big change, and put back if you need it.'],
  'data.backupNow': ['خذ نسخة الآن', 'Take a backup now'],
  'data.backingUp': ['يُؤخذ النسخة…', 'Taking the backup…'],
  'data.backupNowSub': ['نسخة كاملة، محفوظة على الخادم', 'A full copy, kept on the server'],
  'data.backupDone': ['تم: {name}', 'Done: {name}'],
  'data.noBackups': ['لا نسخ بعد', 'No backups yet'],
  'data.noBackupsHint': ['خذ نسخة قبل أي استيراد كبير. النسخة الليلية تعمل وحدها، لكن اليد أسرع.', 'Take one before a large import. The nightly copy runs on its own, but your hand is faster.'],
  'data.download': ['تنزيل', 'Download'],
  'data.restore': ['استرجاع', 'Restore'],
  'data.restoreTitle': ['استرجاع نسخة', 'Restore a backup'],
  'data.restoreWarn': ['سيُستبدل ما في السجل الآن بما في {name}. ما أُدخل بعد تلك النسخة يضيع.', 'What is in the register now will be replaced by {name}. Anything entered after that copy is lost.'],
  'data.restoreType': ['اكتب الكلمة للتأكيد:', 'Type the word to confirm:'],
  'data.restoreWord': ['استرجاع', 'restore'],
  'data.restoreDo': ['استرجع الآن', 'Restore now'],
  'data.restored': ['تم الاسترجاع: {n} سجلًا.', 'Restored: {n} records.'],
  'nav.audit': ['سجل التغييرات', 'Audit log'],
  'nav.settings': ['الإعدادات', 'Settings'],
  'nav.data': ['البيانات', 'Data'],
  'nav.reports': ['التقارير', 'Reports'],

  'audit.title': ['سجل التغييرات', 'Audit log'],
  'audit.lead': ['كل تغيير على سجلات النظام، الأحدث أولًا. {n} سجلًا.', 'Every change to a record, newest first. {n} entries.'],
  'audit.searchPlaceholder': ['ابحث في التفاصيل أو البريد', 'Search the details or an email'],
  'audit.allRecords': ['كل السجلات', 'All records'],
  'audit.allActions': ['كل العمليات', 'All actions'],
  'audit.added': ['إضافة', 'Added'],
  'audit.modified': ['تعديل', 'Modified'],
  'audit.deleted': ['حذف', 'Deleted'],
  'audit.when': ['الوقت', 'When'],
  'audit.who': ['بواسطة', 'By'],
  'audit.record': ['السجل', 'Record'],
  'audit.action': ['العملية', 'Action'],
  'audit.change': ['التغيير', 'Change'],
  'audit.system': ['النظام', 'System'],
  'audit.empty': ['لا توجد تغييرات مطابقة.', 'No matching changes.'],
  'audit.emptyLead': ['جرّب مسح البحث أو اختيار سجل آخر.', 'Try clearing the search or choosing another record.'],
  'audit.entity.equipment': ['الأجهزة', 'Equipment'],
  'audit.entity.inspection': ['الفحوصات', 'Inspections'],
  'audit.entity.fault': ['الأعطال', 'Faults'],
  'audit.entity.user': ['المستخدمون', 'Users'],
  'audit.entity.department': ['الأقسام', 'Departments'],
  'audit.entity.settings': ['إعدادات البريد', 'Mail settings'],

  'dash.compliance': ['نسبة الالتزام', 'Compliance'],
  'dash.complianceHint': ['نسبة الأجهزة التي شهادتها سارية الآن من إجمالي المعمل.', 'Devices whose certificate is valid today, out of the whole lab.'],
  'dash.thisWeek': ['مستحقة هذا الأسبوع', 'Due this week'],
  'dash.soonest': ['الأقرب استحقاقًا', 'Soonest due'],
  'dash.daysLate': ['متأخر {n} يوم', '{n}d late'],
  'dash.daysLeft': ['باقي {n} يوم', '{n}d left'],
  'dash.thisWeekEmpty': ['لا شيء مستحق هذا الأسبوع.', 'Nothing is due this week.'],
  'dash.outList': ['خارج الخدمة', 'Out of service'],
  'dash.outEmpty': ['كل الأجهزة تعمل.', 'Every device is in service.'],
  'dash.recent': ['أحدث الفحوصات', 'Latest inspections'],
  'dash.recentEmpty': ['لم يُسجّل فحص بعد. أول شهادة تظهر هنا.', 'No inspection yet. The first certificate lands here.'],
  'dash.last30': ['آخر ٣٠ يوم', 'Last 30 days'],
  'dash.inspections': ['فحوصات', 'inspections'],
  'dash.passRate': ['نسبة النجاح', 'Pass rate'],
  'dash.updated': ['آخر تحديث', 'Updated'],
  'dash.deptBreakdown': ['توزيع الأقسام', 'By department'],
  'dash.devices': ['أجهزة', 'devices'],
  'dash.emptyTitle': ['السجل فارغ', 'The register is empty'],
  'dash.emptyBody': ['أضف أول جهاز، ويبدأ معيار في حساب استحقاقه من اليوم.', 'Add the first device and Miyar starts counting its due date from today.'],
  'inspection.lead': ['{n} فحص مسجّل.', '{n} inspections recorded.'],
  'inspection.searchPlaceholder': ['ابحث برقم الشهادة أو الجهاز أو الفاحص', 'Search by certificate, device or inspector'],
  'inspection.exportExcel': ['تصدير Excel', 'Export Excel'],
  'inspection.exportPdf': ['تقرير PDF', 'PDF report'],
  'inspection.exporting': ['جارٍ التصدير…', 'Exporting…'],
  'inspection.exported': ['تم تنزيل الملف.', 'File downloaded.'],
  'inspection.exportEmpty': ['لا توجد فحوصات لتصديرها بالمرشحات الحالية.', 'No inspections to export with these filters.'],
  'inspection.allResults': ['كل النتائج', 'All results'],
  'inspection.download': ['الشهادة PDF', 'Certificate PDF'],
  'fault.title': ['الأعطال', 'Faults'],
  'fault.lead': ['{n} بلاغ.', '{n} reports.'],
  'fault.report': ['بلاغ عطل', 'Report a fault'],
  'fault.open': ['مفتوح', 'Open'],
  'fault.closed': ['مغلق', 'Closed'],
  'fault.all': ['الكل', 'All'],
  'fault.empty': ['لا توجد بلاغات.', 'No fault reports.'],
  'fault.emptyHint': [
    'البلاغ يبدأ من زر «بلاغ عطل»: اختر الجهاز، اكتب ما جرى، ويبقى مفتوحًا حتى يُصلح ويُغلق بملاحظة.',
    'A report starts with the "Report a fault" button: pick the device, write what happened, and it stays open until someone fixes it and closes it with a note.'
  ],
  'fault.severity': ['الخطورة', 'Severity'],
  'fault.low': ['منخفضة', 'Low'],
  'fault.medium': ['متوسطة', 'Medium'],
  'fault.high': ['عالية', 'High'],
  'fault.description': ['وصف العطل', 'Fault description'],
  'fault.close': ['إغلاق البلاغ', 'Close report'],
  'fault.resolution': ['ما تم بشأنه', 'What was done'],
  'fault.closedBy': ['أغلقه', 'Closed by'],
  'fault.daysOpen': ['{n} يوم', '{n} days'],

  'inspection.title': ['الفحوصات', 'Inspections'],
  'inspection.certificate': ['رقم الشهادة', 'Certificate'],
  'inspection.passed': ['ناجح', 'Passed'],
  'inspection.failed': ['راسب', 'Failed'],
  'inspection.inspector': ['الفاحص', 'Inspector'],
  'inspection.date': ['تاريخ الفحص', 'Inspected'],
  'inspection.validity': ['مدة الصلاحية', 'Validity'],
  'inspection.nextDue': ['الاستحقاق القادم', 'Next due'],
  'inspection.days': ['يوم', 'days'],
  'inspection.record': ['تسجيل معايرة', 'Record a calibration'],
  'inspection.notes': ['ملاحظات', 'Notes'],
  'inspection.result': ['النتيجة', 'Result'],
  'inspection.empty': ['لا توجد فحوصات.', 'No inspections yet.'],
  'inspection.device': ['الجهاز', 'Device'],
  'inspection.recorded': ['تم تسجيل الفحص', 'Inspection recorded'],
  'inspection.history': ['سجل الفحوصات', 'Inspection history'],
  'dash.headlineAttention': ['{n} أجهزة تحتاج إجراء قبل أن تتأخر.', '{n} devices need action before they lapse.'],
  'dash.headlineClear': ['لا شيء متأخر. شهادات المعمل كلها سارية.', 'Nothing overdue. Every certificate in the lab is valid.'],
  'dash.attentionShort': ['تحتاج إجراء', 'Need action'],
  'dash.trend': ['حركة الفحوصات', 'Inspection activity'],
  'dash.noInspections': ['لا فحوصات في هذا الشهر', 'No inspections this month'],
  'dash.noInspectionsShort': ['لا يوجد', 'none'],
  'dash.title': ['متابعة المعمل', 'Lab overview'],
  'dash.lead': ['ما يحتاج نظرك في {scope}، الآن.', 'What needs your attention in {scope}, right now.'],
  'dash.allDepartments': ['كل الأقسام', 'All departments'],
  'dash.departments': ['الأقسام', 'Departments'],
  'dash.total': ['إجمالي الأجهزة', 'Total devices'],
  'dash.inservice': ['قيد التشغيل', 'In service'],
  'dash.duesoon': ['معايرة قريبة', 'Due soon'],
  'dash.overdue': ['متأخر عن المعايرة', 'Overdue'],
  'dash.outofservice': ['خارج الخدمة', 'Out of service'],
  'dash.attention': ['أجهزة تحتاج متابعة', 'Devices needing attention'],
  'dash.attentionEmpty': ['لا توجد أجهزة متأخرة.', 'Nothing is overdue.'],
  'dash.byDepartment': ['الأقسام', 'Departments'],
  'dash.yourDepartment': ['قسمك', 'Your department'],
  'dash.users': ['المستخدمون', 'Users'],
  'dash.dueWindow': ['قريبة الاستحقاق: خلال {n} يوم.', 'Due soon means within {n} days.'],

  'state.InService': ['قيد التشغيل', 'In service'],
  'state.DueSoon': ['معايرة قريبة', 'Due soon'],
  'state.Overdue': ['متأخر عن المعايرة', 'Overdue'],
  'state.OutOfService': ['خارج الخدمة', 'Out of service'],

  'equip.title': ['الأجهزة', 'Equipment'],
  'equip.details': ['بيانات الجهاز', 'Device details'],
  'equip.lead': ['{n} جهاز في {scope}.', '{n} devices in {scope}.'],
  'equip.printRegister': ['طباعة السجل', 'Print register'],
  'equip.new': ['جهاز جديد', 'New device'],
  'equip.newLead': [
    'خمسة حقول يبدأ بها حساب الاستحقاق: اسم يعرفه المعمل، ورقم تسلسلي، ودورة معايرة. الباقي يمكن إضافته لاحقًا.',
    'Five fields start the due-date clock: a name the lab recognises, a serial, and a calibration interval. The rest can be filled in later.'
  ],
  'equip.editLead': [
    'تعديل بيانات الجهاز لا يغيّر شهاداته المسجّلة؛ هي تبقى كما صدرت.',
    'Editing a device does not change the certificates already issued for it.'
  ],
  'equip.edit': ['تعديل الجهاز', 'Edit device'],
  'equip.label': ['اسم الجهاز', 'Label'],
  'equip.partNumber': ['رقم القطعة', 'Part number'],
  'equip.serialNumber': ['الرقم التسلسلي', 'Serial number'],
  'equip.range': ['المدى', 'Range'],
  'equip.accuracy': ['الدقة', 'Accuracy'],
  'equip.department': ['القسم', 'Department'],
  'equip.interval': ['دورة المعايرة (أيام)', 'Calibration interval (days)'],
  'equip.lastCalibrated': ['آخر معايرة', 'Last calibrated'],
  'equip.nextDue': ['الاستحقاق القادم', 'Next due'],
  'equip.state': ['الحالة', 'State'],
  'equip.daysLeft': ['متبقي {n} يوم', '{n} days left'],
  'equip.dueToday': ['يستحق اليوم', 'Due today'],
  'equip.overdueBy': ['متأخر {n} يوم', '{n} days overdue'],
  'equip.noDue': ['بدون تاريخ استحقاق', 'No due date'],
  'equip.search': ['ابحث بالاسم أو التسلسلي أو رقم القطعة', 'Search label, serial or part number'],
  'equip.allStates': ['كل الحالات', 'All states'],
  'equip.allDepartments': ['كل الأقسام', 'All departments'],
  'equip.empty': ['لا توجد أجهزة مطابقة.', 'No devices match.'],
  'equip.emptyHint': ['جرّب كلمة بحث أخرى أو غيّر الفلتر.', 'Try another search or change the filter.'],
  'equip.count': ['{n} نتيجة', '{n} results'],
  'equip.photo': ['صورة الجهاز', 'Device photo'],
  'equip.noPhoto': ['لا توجد صورة لهذا الجهاز.', 'No photo for this device.'],
  'equip.qr': ['كود الجهاز', 'Device code'],
  'equip.qrPublic': ['صفحة الجهاز العامة', 'Public device page'],
  'equip.qrHint': [
    'يفتحها أي شخص يمسح الكود المطبوع على الجهاز، وتُظهر ما على الجهاز فقط.',
    'Anyone who scans the code printed on the device opens it. It shows only what is on the device.'
  ],
  'equip.deleteWarning': ['سيُحذف الجهاز نهائيًا.', 'The device will be removed permanently.'],
  'equip.created': ['تمت إضافة الجهاز.', 'Device created.'],
  'equip.updated': ['تم حفظ التعديلات.', 'Changes saved.'],
  'equip.imageHint': ['JPG أو PNG أو WebP، حتى ٥ ميجابايت.', 'JPG, PNG or WebP, up to 5 MB.'],
  'equip.imageUploaded': ['تم رفع الصورة.', 'Photo uploaded.'],

  'dept.title': ['الأقسام', 'Departments'],
  'dept.lead': ['الأقسام وعدد أجهزتها ومستخدميها.', 'Departments with their device and user counts.'],
  'dept.new': ['قسم جديد', 'New department'],
  'dept.edit': ['تعديل القسم', 'Edit department'],
  'dept.nameAr': ['الاسم بالعربية', 'Arabic name'],
  'dept.nameEn': ['الاسم بالإنجليزية', 'English name'],
  'dept.code': ['الكود', 'Code'],
  'dept.active': ['نشط', 'Active'],
  'dept.inactive': ['موقوف', 'Inactive'],
  'dept.equipment': ['الأجهزة', 'Devices'],
  'dept.users': ['المستخدمون', 'Users'],
  'dept.empty': ['لا توجد أقسام.', 'No departments yet.'],
  'dept.deactivateWarning': ['سيُوقف القسم، وتبقى بياناته كما هي.', 'The department is deactivated and its data stays.'],

  'users.title': ['حسابات المعمل', 'Lab accounts'],
  'users.search': ['ابحث بالاسم أو اسم المستخدم', 'Search by name or username'],
  'users.lead': ['{n} حسابًا في كل الأقسام.', '{n} accounts across every department.'],
  'users.new': ['حساب جديد', 'New account'],
  'users.edit': ['تعديل المستخدم', 'Edit user'],
  'users.name': ['الاسم', 'Full name'],
  'users.email': ['البريد الإلكتروني', 'Email'],
  'users.role': ['الصلاحية', 'Role'],
  'users.department': ['القسم', 'Department'],
  'users.active': ['نشط', 'Active'],
  'users.lastLogin': ['آخر دخول', 'Last sign-in'],
  'users.never': ['لم يدخل بعد', 'Never'],
  'users.password': ['كلمة المرور', 'Password'],
  'users.passwordHint': ['٨ أحرف على الأقل.', 'At least 8 characters.'],
  'users.empty': ['لا توجد حسابات بعد. أول حساب يُنشأ من هنا.', 'No accounts yet. The first one is created here.'],
  'users.resetTitle': ['تعيين كلمة مرور جديدة', 'Set a new password'],
  'users.resetDone': ['تم تعيين كلمة المرور.', 'Password set.'],

  'account.title': ['حسابي', 'My account'],
  'account.lead': ['بيانات حسابك وكلمة المرور.', 'Your account and your password.'],
  'account.current': ['كلمة المرور الحالية', 'Current password'],
  'account.new': ['كلمة المرور الجديدة', 'New password'],
  'account.confirm': ['تأكيد كلمة المرور', 'Confirm new password'],
  'account.mismatch': ['كلمتا المرور غير متطابقتين.', 'The passwords do not match.'],
  'account.saved': ['تم تغيير كلمة المرور.', 'Password changed.'],
  'account.emailTitle': ['تغيير بريد الدخول', 'Change sign-in email'],
  'account.emailNew': ['البريد الإلكتروني الجديد', 'New email address'],
  'account.emailHint': ['هو اللي هتدخل بيه من المرة الجاية.', 'This is what you will sign in with from now on.'],
  'account.emailSubmit': ['تغيير البريد', 'Change email'],
  'account.emailSaved': ['تم تغيير بريد الدخول. الجلسة الحالية شغالة زي ما هي.', 'Sign-in email changed. Your current session stays signed in.'],
  'account.language': ['اللغة', 'Language'],
  'account.languageHint': [
    'تتبدل لغة الواجهة ولغة ردود الخادم معًا.',
    'Switches the interface and the server replies together.'
  ],

  'wiz.open': ['سجّل معايرة', 'Record a calibration'],
  'wiz.title': ['تسجيل معايرة', 'Record a calibration'],
  'wiz.stepDevice': ['الجهاز', 'The device'],
  'wiz.stepResult': ['النتيجة', 'The result'],
  'wiz.stepConfirm': ['التأكيد', 'Confirm'],
  'wiz.findDevice': ['أي جهاز عايرته؟', 'Which device did you calibrate?'],
  'wiz.findDeviceHint': ['اكتب اسم الجهاز أو الرقم التسلسلي أو رقم القطعة', 'Type the label, the serial, or the part number'],
  'wiz.noDevice': ['لا يوجد جهاز بهذا الوصف. جرّب جزءًا من الاسم أو الرقم التسلسلي.', 'No device matches that. Try part of the label or the serial.'],
  'wiz.result': ['ما نتيجة المعايرة؟', 'What was the result?'],
  'wiz.pass': ['ناجحة', 'Passed'],
  'wiz.passHint': ['الجهاز صالح، وتُصدر له شهادة جديدة.', 'The device is good and a new certificate is issued.'],
  'wiz.fail': ['راسبة', 'Failed'],
  'wiz.failHint': ['يخرج الجهاز من الخدمة حتى يُصلح.', 'The device leaves service until it is fixed.'],
  'wiz.date': ['تاريخ المعايرة', 'Date of calibration'],
  'wiz.validity': ['صلاحية الشهادة (أيام)', 'Certificate valid for (days)'],
  'wiz.validityHint': ['مأخوذة من دورة الجهاز، ويمكن تعديلها.', 'Taken from the device interval; you can change it.'],
  'wiz.notes': ['ملاحظات', 'Notes'],
  'wiz.notesHint': ['أي شيء يجب أن يُقرأ بعد سنة من الآن.', 'Anything that should still make sense a year from now.'],
  'wiz.back': ['رجوع', 'Back'],
  'wiz.next': ['التالي', 'Next'],
  'wiz.save': ['تسجيل المعايرة', 'Record the calibration'],
  'wiz.confirmHint': ['راجع السطرين، ثم سجّل. تُصدر الشهادة فورًا.', 'Check the two lines, then record. The certificate is issued immediately.'],
  'wiz.doneTitle': ['تم. الشهادة صادرة.', 'Done. The certificate is issued.'],
  'wiz.openCertificate': ['فتح الشهادة', 'Open the certificate'],
  'wiz.another': ['معايرة أخرى', 'Another one'],
  'wiz.mine': ['آخر ما سجّلته', 'What you recorded'],
  'wiz.mineEmpty': ['لم تسجّل معايرة بعد. الزر أعلاه يبدأ الأولى.', 'You have not recorded one yet. The button above starts the first.'],
  'inspection.emptyAction': ['سجّل أول معايرة', 'Record the first calibration'],
  'inspection.emptyHint': ['كل شهادة تبدأ بجهاز ونتيجة. الخطوة الأولى زر واحد.', 'Every certificate starts with a device and a result. The first step is one button.'],
  'users.leadDetail': [
    'كل حساب في المعمل، في أي قسم. افتح أي اسم لترى ملفه وما سُجّل عليه.',
    'Every account in the lab, in any department. Open a name to see the record and what has been logged against it.'
  ],
  'users.username': ['اسم المستخدم', 'Username'],
  'users.usernameHint': ['٣ أحرف على الأقل، بلا مسافات.', 'At least 3 characters, no spaces.'],
  'users.roleTech': ['فني', 'Technician'],
  'users.roleAdmin': ['مسؤول', 'Administrator'],
  'users.chooseDepartment': ['اختر القسم', 'Choose a department'],
  'users.address': ['العنوان', 'Address'],
  'users.addressHint': ['المدينة، الشارع', 'City, street'],
  'users.hireYear': ['سنة التعيين', 'Year joined'],
  'users.create': ['إنشاء الحساب', 'Create account'],
  'users.created': ['أُنشئ الحساب: ', 'Account created: '],
  'users.allDepartments': ['كل الأقسام', 'All departments'],
  'users.count': ['{n} مستخدم', '{n} users'],
  'users.loading': ['جارٍ تحميل الحسابات…', 'Loading the accounts…'],
  'users.disabled': ['موقوف', 'Disabled'],
  'users.complaintCount': ['{n} شكوى', '{n} complaints'],
  'users.noComplaints': ['بلا شكاوى', 'No complaints'],
  'users.noMatch': [
    'لا يوجد حساب بهذا الوصف. جرّب جزءًا من الاسم أو اسم المستخدم.',
    'No account matches that. Try part of the name or the username.'
  ],
  'profile.loading': ['جارٍ فتح الملف…', 'Opening the record…'],
  'profile.back': ['كل المستخدمين', 'All users'],
  'profile.complain': ['تسجيل شكوى', 'Record a complaint'],
  'profile.record': ['الملف', 'The record'],
  'profile.notRecorded': ['غير مسجل', 'Not recorded'],
  'profile.status': ['الحالة', 'Status'],
  'profile.complaints': ['الشكاوى', 'Complaints'],
  'profile.complaintsOn': ['نعم، سبق تسجيل شكاوى', 'Yes, there are complaints on record'],
  'profile.complaintsNone': ['لا، لا توجد شكاوى', 'No complaints on record'],
  'profile.complaintsSummary': ['{n} شكوى، منها {open} مفتوحة.', '{n} recorded, {open} still open.'],
  'profile.complaintsEmpty': ['لم تُسجَّل أي شكوى ضد هذا المستخدم.', 'Nothing has been recorded against this user.'],
  'profile.subject': ['الموضوع', 'Subject'],
  'profile.details': ['التفاصيل', 'Details'],
  'profile.saveComplaint': ['حفظ الشكوى', 'Save complaint'],
  'profile.resolved': ['مغلقة', 'Resolved'],
  'profile.open': ['مفتوحة', 'Open'],
  'profile.resolution': ['الإجراء: ', 'Resolution: '],
  'profile.resolutionHint': ['ما الذي جرى لحلّها؟', 'What was done about it?'],
  'profile.closeComplaint': ['إغلاق الشكوى', 'Close this complaint'],
  'audit.kind.equipment': ['جهاز', 'Equipment'],
  'audit.kind.inspection': ['فحص', 'Inspection'],
  'audit.kind.fault': ['بلاغ عطل', 'Fault'],
  'audit.kind.user': ['مستخدم', 'User'],
  'audit.kind.department': ['قسم', 'Department'],
  'audit.kind.settings': ['إعدادات البريد', 'Mail settings'],
  'audit.export': ['تصدير السجل', 'Export the log'],
  'audit.exporting': ['جارٍ تجهيز الملف…', 'Preparing the file…'],
  'audit.exported': ['تم تنزيل السجل كاملًا.', 'The whole log was downloaded.'],
  'audit.exportEmpty': ['لا يوجد ما يُصدَّر بهذه المرشحات.', 'Nothing to export with these filters.'],
  'common.loading': ['جارٍ التحميل…', 'Loading…'],
  'common.error': ['لم تكتمل العملية', 'That did not go through'],
  'common.admin': ['مسؤول', 'Admin'],
  'common.user': ['مستخدم', 'User'],
  'common.notFound': ['الصفحة غير موجودة', 'Page not found'],
  'common.notFoundHint': ['الرابط غير صحيح أو أُزيلت الصفحة.', 'The link is wrong or the page was removed.'],
  'common.goHome': ['العودة للمتابعة', 'Back to overview'],
  'common.required': ['مطلوب', 'Required'],
  'common.optional': ['اختياري', 'Optional'],
  'common.of': ['من', 'of'],
  'common.saving': ['جارٍ الحفظ…', 'Saving…'],
  'field.date': ['التاريخ', 'Date'],
  'field.dateInvalid': [
    'التاريخ بصيغة يوم/شهر/سنة، مثل 21/12/2026.',
    'Write the date as day/month/year, for example 21/12/2026.'
  ]
} as const;

export type MessageKey = keyof typeof messages;

interface LanguageContextValue {
  lang: Lang;
  dir: 'rtl' | 'ltr';
  isRtl: boolean;
  t: (key: MessageKey, vars?: Record<string, string | number>) => string;
  setLang: (lang: Lang) => void;
  toggle: () => void;
  /** Department and state names arrive in both languages in the payload; this picks one. */
  pick: (ar: string | null | undefined, en: string | null | undefined) => string;
}

const LanguageContext = createContext<LanguageContextValue | null>(null);

const STORAGE_KEY = 'miyar.lang';

function initialLang(): Lang {
  try {
    return localStorage.getItem(STORAGE_KEY) === 'en' ? 'en' : 'ar';
  } catch {
    return 'ar';
  }
}

export function LanguageProvider({ children }: { children: React.ReactNode }) {
  const [lang, setLangState] = useState<Lang>(initialLang);

  useEffect(() => {
    document.documentElement.lang = lang;
    document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr';
    setRequestLanguage(lang);
    try {
      localStorage.setItem(STORAGE_KEY, lang);
    } catch {
      /* ignore */
    }
  }, [lang]);

  const setLang = useCallback((next: Lang) => setLangState(next), []);
  const toggle = useCallback(() => setLangState((current) => (current === 'ar' ? 'en' : 'ar')), []);

  const t = useCallback(
    (key: MessageKey, vars?: Record<string, string | number>) => {
      const entry = messages[key];
      let text: string = entry ? entry[lang === 'ar' ? 0 : 1] : key;
      if (vars) {
        Object.entries(vars).forEach(([name, value]) => {
          text = text.split(`{${name}}`).join(String(value));
        });
      }
      return text;
    },
    [lang]
  );

  const pick = useCallback(
    (ar: string | null | undefined, en: string | null | undefined) => {
      const chosen = lang === 'ar' ? ar || en : en || ar;
      return chosen ?? '—';
    },
    [lang]
  );

  const value = useMemo<LanguageContextValue>(
    () => ({ lang, dir: lang === 'ar' ? 'rtl' : 'ltr', isRtl: lang === 'ar', t, setLang, toggle, pick }),
    [lang, t, setLang, toggle, pick]
  );

  return <LanguageContext.Provider value={value}>{children}</LanguageContext.Provider>;
}

export function useLanguage(): LanguageContextValue {
  const context = useContext(LanguageContext);
  if (!context) throw new Error('useLanguage must be used inside LanguageProvider');
  return context;
}
