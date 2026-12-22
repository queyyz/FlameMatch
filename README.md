# VR Fire Safety Training

ระบบฝึกดับเพลิงเบื้องต้นในความเป็นจริงเสมือน (VR) สำหรับ Meta Quest 2 พัฒนาด้วย Unity 6.3 (URP, XR Interaction Toolkit, OpenXR)

*A virtual-reality fire-extinguisher training system for Meta Quest 2, built with Unity 6.3. The training rules, PASS check, evacuation warnings and scoring follow the project proposal and are covered by automated tests.*

> repo นี้รวบรวมเฉพาะโค้ดและเอกสารที่ผมเขียนเอง ไม่มีโมเดล ฉาก และเอฟเฟกต์จาก Unity Asset Store เพราะสัญญาอนุญาตของแพ็กเหล่านั้นห้ามแจกต่อ

## ผู้ฝึกทำอะไรได้บ้าง
- ประเมินว่าไฟไหม้อะไร แล้วตัดสินใจว่าจะดับเองหรืออพยพ
- เลือกถังดับเพลิงจาก 6 ชนิด ถ้าเลือกผิดจะเกิดผลตามจริง:
  - CO2 กับไฟ A: ไฟกลับมาลุกใหม่
  - น้ำกับไฟ B: ไฟลาม
  - น้ำหรือโฟมกับไฟ C หรือ K: นับเป็นข้อผิดพลาดวิกฤต
- ใช้ถังตามลำดับ **PASS**: ดึงสลัก → เล็งที่ฐานไฟ → บีบคันฉีด → ส่ายซ้าย-ขวา ระบบตรวจทั้งลำดับและท่าทาง
- ระบบเตือนให้อพยพเมื่อไฟใหญ่เกินไป สารในถังหมด ทำผิดวิกฤต หรือใช้เวลานานเกิน
- จบด่านได้รับคะแนน คำแนะนำภาษาไทย และผลถูกบันทึกเป็น JSON และ CSV สำหรับผู้ประเมิน

## จุดเด่นทางเทคนิค
- **แยกกฎออกจาก Unity** ([Assets/FireSafetyTraining/Scripts/Core](Assets/FireSafetyTraining/Scripts/Core))
  - เขียนเป็น C# ล้วน ใช้ asmdef แบบ `noEngineReferences` จึงทดสอบนอก Unity ได้
  - ประกอบด้วยตารางถังกับประเภทไฟ, โมเดลไฟ (ระดับ 0–100, โต +1/วินาที, ฉีดถูกที่ฐาน −8/วินาที, สารในถัง 10 วินาที), ลำดับ PASS, การคิดคะแนน และการส่งออก CSV
- **คิดคะแนนตาม RULE-07**
  - แต่ละหัวข้อมีน้ำหนัก และหัวข้อที่ไม่เกี่ยวกับเส้นทางที่ผู้ฝึกเลือก (N/A) จะถูกตัดออก
  - ตัดสินผ่านที่ 80 จากค่าก่อนปัดเศษ
  - ผลมี 5 แบบ: ผ่าน, ควรฝึกเพิ่ม, ยุติเพื่อความปลอดภัย, หยุดกลางคัน, ข้อมูลไม่ครบ
- **ชุดทดสอบ 23 กรณี** ([Tools/CoreTestRunner](Tools/CoreTestRunner)) ครอบคลุมตาราง, โมเดลไฟ, คำเตือน, PASS, ขอบเขตคะแนน 0/79/80/100, ตัวอย่างคะแนนในเอกสาร และการเขียนไฟล์แบบ atomic
- **ระบบฝึกในฉาก** ([ProposalTrainingSession.cs](Assets/FireSafetyTraining/Scripts/Gameplay/ProposalTrainingSession.cs))
  - เริ่มทำงานเองในฉากที่มีไฟจุดเดียว
  - ตัดสินแต่ละขั้นครั้งเดียวจากการกระทำครั้งแรก
  - รองรับทั้งการเลือกถังจากแถบด้านล่างและการหยิบด้วยมือใน VR
- **หน้าวิธีเล่นแบบเปิด/ปิดได้** ([TrainingInstructionSign.cs](Assets/FireSafetyTraining/Scripts/Gameplay/TrainingInstructionSign.cs))
  - เปิดด้วย Tab หรือปุ่ม X มือซ้าย และเกมหยุดระหว่างเปิด
  - ตารางเลือกถังในหน้านี้สร้างจากกฎชุดเดียวกับที่ใช้คิดคะแนน
- **ภาษาไทยบน Quest** ใช้ฟอนต์ Sarabun (SIL OFL) ที่ใส่มาในโปรเจกต์

## ปุ่มควบคุม

| ทำอะไร | คีย์บอร์ด | Quest |
|---|---|---|
| วิธีเล่น | Tab | X มือซ้าย |
| เลือกถัง | 1–6 | A ถัดไป, B ก่อนหน้า |
| ดึงสลัก | R | Grip มือซ้าย |
| ฉีด | Space (กดค้าง) | Trigger มือขวา |
| อพยพ | X | ปุ่มเมนูมือซ้าย |
| ตอบใช่ / ไม่ | Y / N | A / B |

## รันชุดทดสอบ
ใช้ Windows PowerShell 5.1 และไม่ต้องติดตั้ง Unity

```powershell
powershell -ExecutionPolicy Bypass -File Tools\CoreTestRunner\run-tests.ps1
```

## เปิดใน Unity
repo นี้มีแค่โค้ด ถ้าต้องการเล่นจริงต้องมีฉากและโมเดลประกอบ:
1. ติดตั้ง Unity 6000.3 (6.3 LTS) พร้อม Android Build Support
2. เปิดโฟลเดอร์นี้ด้วย Unity Hub แพ็กเกจใน [Packages/manifest.json](Packages/manifest.json) จะโหลดให้เอง
3. นำเข้าโมเดลห้อง ถังดับเพลิง และเอฟเฟกต์ไฟและควันเอง แล้วสร้างฉากที่มี `FireSimulation` + `FireTypeTag` 1 จุด และถังที่มี `SprayController` + `ExtinguisherTypeTag` ระบบฝึกจะเริ่มทำงานเอง

ดูโครงสร้างเพิ่มเติมได้ที่ [ARCHITECTURE.md](Assets/FireSafetyTraining/ARCHITECTURE.md)

## ข้อจำกัดที่รู้อยู่
- ยังไม่มีคำถามประเมินประเภทไฟ ปุ่มแจ้งเหตุ และด่านอพยพในฉาก VR หัวข้อเหล่านี้นับเป็น N/A
- ตารางถังและน้ำหนักคะแนนยังเป็นฉบับร่าง (`0.1-draft`) รอผู้เชี่ยวชาญด้านอัคคีภัยตรวจ
- ใช้เพื่อการฝึกเท่านั้น ไม่ใช่คู่มือปฏิบัติในเหตุการณ์จริง

## เครดิตและสัญญาอนุญาต
- ฟอนต์ Sarabun © The Sarabun Project Authors, SIL Open Font License 1.1 ([สัญญาอนุญาต](Assets/Resources/Fonts/Sarabun-OFL.txt))
- **แพ็กเกจที่ระบุใน [Packages/manifest.json](Packages/manifest.json) ไม่ได้อยู่ใน repo นี้** ได้แก่ Unity XR Interaction Toolkit, OpenXR, URP และ Meta XR SDK Unity Package Manager จะดาวน์โหลดให้ตอนเปิดโปรเจกต์ และแต่ละแพ็กเกจใช้สัญญาอนุญาตของผู้พัฒนาเอง
- **โมเดล ฉาก และเอฟเฟกต์ที่ใช้ในเกมฉบับเต็ม** มาจาก Unity Asset Store และไม่ได้แจกจ่ายใน repo นี้
- **โค้ดใน repo นี้:** © Tanapol Treerattananupap (โครงงานเดี่ยว) สงวนลิขสิทธิ์ เผยแพร่เพื่อแสดงผลงาน
