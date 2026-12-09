# XR Boxing + AI Bot

เปิดโปรเจกต์ `VRProject-week10` ด้วย Unity **2022.3.62f2** แล้วเปิด [BoxingArena](Assets/Scenes/BoxingArena.unity) และกด Play ฉากนี้อยู่ใน Build Settings เรียบร้อยแล้ว

## เล่น

- ดันจอยสติ๊กขวาเพื่อเดินตามทิศที่มอง แขนและกล้องใช้การติดตามของ OpenXR
- เหวี่ยงมือซ้ายหรือขวาเข้าหาหัวหรือลำตัวของบอต การวางมือค้างหรือเดินชนไม่คิดเป็นหมัด ตีหัวลด 2 HP และตีตัวลด 1 HP
- เดินเข้าใกล้ลูกสีทองให้ครบ **5 ลูก** เพื่อจบรอบ ใช้ฉากกั้นหลบบอตได้ บอตเดินอ้อมฉากกั้นผ่าน NavMesh และโจมตีเมื่ออยู่ในระยะและไม่มีสิ่งกีดขวาง
- โดนต่อยเสีย **10 HP** และเห็นสีแดงจางบนกล้อง เมื่อ HP หมดหรือเก็บครบ ให้กด **A** ที่มือขวาเพื่อเริ่มรอบใหม่

ใน Unity Editor ให้เปิด Game view แล้วกด **Play** จากนั้นคลิกใน Game ให้คีย์บอร์ดส่งคำสั่งเข้าเกม

1. ใช้ปุ่มลูกศรเพื่อเดิน ลองยืนรอบอตวิ่งเข้าหา เมื่อบอตต่อย HP จะลดและหน้าจอจะแดงจาง
2. กด **Y** เพื่อเลือกมือขวา หรือ **T** เพื่อเลือกมือซ้าย ตรวจว่า Simulator อยู่ในโหมด **Position** โดยใช้ปุ่ม **3** สลับ แล้วใช้ **W/A/S/D** ขยับมือ และ **Q/E** ปรับระดับ ยื่นมือไปให้โดนหัวหรืออกของบอตจากด้านนอก hitbox จากนั้นดึงมือกลับก่อนต่อยซ้ำ
3. เดินผ่านไอเท็มทองให้ครบ 5 ลูกเพื่อจบรอบ หรือรอจน HP หมด แล้วกด **Enter** เพื่อเริ่มใหม่

## แอนิเมชันของบอต

เปิด [Boxer.controller](Assets/Animations/Boxer.controller) เพื่อดูคลิปที่ผูกไว้ในช่อง **Motion** ของแต่ละ State

| State | คลิป |
| --- | --- |
| Walk | Mixamo Walking แบบ In Place ตั้งให้เล่นวนลูป |
| Punch | Mixamo Boxing Leading Hand Jab แบบ In Place ตั้งให้เล่นครั้งเดียว |

ทั้งสองคลิปใช้ Humanoid Rig ส่วน Idle, Hithead, Hitbody, Stunned และ Getting Up ใช้คลิปเดิมของโปรเจกต์ บอตใช้ NavMesh ในการเดิน และใช้จังหวะดาเมจหลัง Trigger `Punch` ที่กำหนดใน [BoxingBot.cs](Assets/Script/BoxingBot.cs)

## เปิดบนแว่น

สำหรับ PC VR ให้เลือก OpenXR runtime ของแว่นบน Windows สำหรับแอป Quest ให้ติดตั้ง Android Build Support, SDK/NDK และ OpenJDK สำหรับ Unity รุ่นนี้ แล้วสลับ Build Target เป็น Android โปรเจกต์ตั้ง OpenXR, Meta Quest Support, IL2CPP และ ARM64 ไว้แล้ว ก่อน Build ให้ตรวจ Project Validation ของ OpenXR สำหรับอุปกรณ์เป้าหมาย
