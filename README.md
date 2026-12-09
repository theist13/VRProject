# XR Boxing + AI Bot

เปิดโปรเจกต์ `VRProject-week10` ด้วย Unity **2022.3.62f2** แล้วเปิด [BoxingArena](Assets/Scenes/BoxingArena.unity) และกด Play ฉากนี้อยู่ใน Build Settings เรียบร้อยแล้ว

## เล่น

- ดันจอยสติ๊กขวาเพื่อเดินตามทิศที่มอง แขนและกล้องใช้การติดตามของ OpenXR
- เหวี่ยงมือซ้ายหรือขวาเข้าหาหัวหรือลำตัวของบอต การวางมือค้างหรือเดินชนไม่คิดเป็นหมัด ตีหัวลด 2 HP และตีตัวลด 1 HP
- เดินเข้าใกล้ลูกสีทองให้ครบ **5 ลูก** เพื่อจบรอบ ใช้ฉากกั้นหลบบอตได้ บอตสองตัวเดินอ้อมฉากกั้นผ่าน NavMesh และโจมตีเมื่ออยู่ในระยะและไม่มีสิ่งกีดขวาง
- โดนต่อยเสีย **10 HP** และเห็นสีแดงจางบนกล้อง เมื่อ HP หมดหรือเก็บครบ ให้กด **A** ที่มือขวาเพื่อเริ่มรอบใหม่

ใน Editor ที่ใช้ XR Device Simulator ใช้ปุ่มลูกศรเพื่อเดินและ **Enter** เพื่อเริ่มรอบใหม่ การขยับมือยังใช้ปุ่มของ Simulator เช่น กด **Y** เลือกมือขวาแล้วขยับตำแหน่งมือให้เกิดจังหวะหมัด

## ใส่แอนิเมชันเพิ่ม

เปิด [Boxer.controller](Assets/Animations/Boxer.controller) ใน Animator แล้วคลิกแต่ละ State ตั้ง **Motion** ใน Inspector ตามตาราง

| State | คลิปที่จะใส่ |
| --- | --- |
| Walk | ท่าเดิน Humanoid แบบวนลูปและอยู่กับที่ |
| Punch | ท่าต่อย Humanoid แบบเล่นครั้งเดียวและอยู่กับที่ |

Idle, Hithead, Hitbody, Stunned และ Getting Up ใช้คลิป Humanoid ที่มีในโปรเจกต์แล้ว บอตเดินด้วย NavMesh และคำนวณจังหวะโดนต่อยตามเวลา **0.32 วินาที** หลังสั่ง Trigger `Punch` หากคลิปใหม่กระทบเร็วหรือช้ากว่านี้ ให้ปรับเวลาใน [BoxingBot.cs](Assets/Script/BoxingBot.cs) ให้ตรงกับจังหวะหมัด

## เปิดบนแว่น

สำหรับ PC VR ให้เลือก OpenXR runtime ของแว่นบน Windows สำหรับแอป Quest ให้ติดตั้ง Android Build Support, SDK/NDK และ OpenJDK สำหรับ Unity รุ่นนี้ แล้วสลับ Build Target เป็น Android โปรเจกต์ตั้ง OpenXR, Meta Quest Support, IL2CPP และ ARM64 ไว้แล้ว ก่อน Build ให้ตรวจ Project Validation ของ OpenXR สำหรับอุปกรณ์เป้าหมาย
