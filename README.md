# FlameMatch

**ดูไฟให้ออก เลือกถังดับเพลิงให้ตรง** เกมฝึกอิสระสั้น ๆ สร้างด้วย Unity 6.3 เล่นบนคอมพิวเตอร์ได้ทันที และมีโค้ดรองรับแว่น VR ผ่าน OpenXR

*A small free-practice game about matching the right fire extinguisher to the right fire. Built with Unity 6.3; the whole world is generated from code.*

![กำลังดับไฟน้ำมันในกระทะด้วยถังสารเคมีเปียก](docs/play.png)

## เล่นอย่างไร
1. เลือกไฟประเภท A, B, C หรือ K หรือกดสุ่มแล้วดูเองว่าไฟไหม้อะไร
2. เลือกถังจาก 6 ชนิด ถังผิดชนิดให้ผลต่างกันไป เช่น ไฟกลับมาลุก ไฟลาม หรือเกิดอันตรายจนรอบนั้นจบทันที
3. ดึงสลัก เล็งที่ฐานไฟ บีบคัน แล้วส่ายซ้าย-ขวา (PASS)
4. ไฟใหญ่เกินไปหรือไม่มั่นใจ ถอยออกได้ทุกเมื่อ และไม่ถือว่าผิด

จบรอบแล้วเกมบอกว่าถังไหนใช้ได้ ถังแรกที่ฉีดตรงกับไฟไหม และทำ PASS ครบไหม ไม่มีคะแนน ไม่เก็บข้อมูลผู้เล่น

| ถังไหนใช้กับไฟอะไร | สรุปท้ายรอบ |
|---|---|
| ![ตารางถังกับประเภทไฟ](docs/guide.png) | ![หน้าสรุปผล](docs/result.png) |

## ปุ่ม

| ทำอะไร | คอมพิวเตอร์ | แว่น VR |
|---|---|---|
| เดิน / มอง | W A S D / เมาส์ | จอยซ้าย / หันศีรษะ, จอยขวา |
| เลือกถัง | 1-6, ล้อเมาส์ หรือมองที่ถังแล้วกด E | A / B หรือชี้แล้วกด Grip ขวา |
| ดึงสลัก | R | Grip ซ้าย |
| ฉีด | คลิกซ้ายหรือ Space ค้าง | Trigger ขวาค้าง |
| ถอยออก | X | Y |
| คู่มือ / พัก | Tab / Esc | X / Menu |

## เปิดโปรเจกต์
1. ติดตั้ง Unity 6000.3 (6.3 LTS)
2. เปิดโฟลเดอร์นี้ใน Unity Hub แล้วเปิดฉาก `Assets/FlameMatch/FlameMatch.unity`
3. กด Play

## โครงสร้าง

| ที่อยู่ | หน้าที่ |
|---|---|
| [Assets/FlameMatch/Rules](Assets/FlameMatch/Rules) | กฎทั้งหมดเป็น C# ล้วน ไม่อ้างถึง Unity: ตารางถังกับไฟ, การโตของไฟ, ลำดับ PASS และหนึ่งรอบการฝึก |
| [Assets/FlameMatch/Game](Assets/FlameMatch/Game) | ห้อง ไฟ ถัง ผู้เล่น ปุ่ม และหน้าจอ สร้างจากรูปทรงพื้นฐาน อนุภาค และเสียงที่คำนวณในโค้ด |
| [Assets/FlameMatch/Editor](Assets/FlameMatch/Editor) | สร้างฉากและการตั้งค่าโปรเจกต์ใหม่จากเมนู `FlameMatch > Rebuild project assets` |
| [Tools/RulesCheck](Tools/RulesCheck) | ตรวจกฎ 24 ข้อโดยไม่ต้องเปิด Unity |

ตารางในคู่มือ คำอธิบายเมื่อเลือกผิด และผลในเกม มาจาก [ExtinguisherRules.cs](Assets/FlameMatch/Rules/ExtinguisherRules.cs) ที่เดียว

```powershell
powershell -ExecutionPolicy Bypass -File Tools\RulesCheck\run-checks.ps1
```

## ข้อจำกัด
- เป็นสื่อเรียนรู้เบื้องต้น **ไม่แทนการอบรมดับเพลิงจริง** ตารางและตัวเลขยังไม่ผ่านการตรวจโดยผู้เชี่ยวชาญ และตัวเลขตั้งไว้เพื่อการเล่น ไม่ใช่ค่าจากการทดลอง
- ทดสอบบนคอมพิวเตอร์แล้ว **ยังไม่ได้ทดสอบบนแว่น VR จริง**

## เครดิต
- โค้ด: © Tanapol Treerattananupap (โครงงานเดี่ยว) สงวนลิขสิทธิ์ เผยแพร่เพื่อแสดงผลงาน
- ฟอนต์ [Sarabun](https://fonts.google.com/specimen/Sarabun) ใช้ตาม [SIL Open Font License](Assets/Resources/Fonts/Sarabun-OFL.txt)
- ไม่มีโมเดล ภาพ หรือเสียงจาก Asset Store
