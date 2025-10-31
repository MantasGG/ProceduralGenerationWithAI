# 🧠 AI Procedural World Builder (Unity 6)

An AI-assisted Unity tool that **builds and expands 3D worlds** using natural-language prompts powered by **OpenAI’s GPT models**.  
Type something like:

> “There is a mountain. Trees are around the mountain.”

and the system will dynamically spawn prefabs — grounded on terrain, spaced apart, and positioned naturally.

---

## 🌍 Overview

- 🧩 **AI-driven world generation** using OpenAI’s ChatGPT API  
- 🌱 **Procedural placement** — terrain-aware and overlap-free  
- 🏔 **Dynamic prefab catalog** — uses any prefabs you add  
- 💬 **Prompt-based expansion** — builds on the existing world  
- ⚙️ **Works out of the box in Unity 6.2** (`SampleScene` included)

---

## 🚀 Quick Start

1. **Open `SampleScene`**  
   The scene already includes:
   - `Terrain`
   - `Systems` GameObject with:
     - `AiWorldManager`
     - `AiClient`
     - `ProceduralObjectFactory`
   - A simple prompt UI (input + submit button)

2. **Add your OpenAI API key**
   - Select the **Systems** GameObject.
   - In the **AiClient** component, paste your API key from  
     [https://platform.openai.com/account/api-keys](https://platform.openai.com/account/api-keys).
   - Default model: `gpt-4o-mini` (fast & low cost).

3. **Add prefabs**
   - Place all prefabs you want the AI to use in:  
     ```
     Assets/Prefabs/
     ```
   - Example:  
     `pp_tree_01.prefab`, `pp_rock_moss.prefab`, `house.prefab`, `mountain.prefab`
   - Prefab names automatically become AI “types”.

4. **Play and prompt**
   - Enter **Play Mode**.
   - Type prompts like:
     ```
     There is a house.
     Add trees around the house.
     Rocks near the trees.
     ```
   - Objects appear dynamically — placed, scaled, and grounded.
   <img width="2009" height="1128" alt="image" src="https://github.com/user-attachments/assets/94343932-c211-4f80-aa1f-4fdf6b68768a" />

---

## ⚙️ How It Works

| Step | Description |
|------|--------------|
| 1️⃣ | `PromptUI` captures your text prompt. |
| 2️⃣ | `AiWorldManager` sends the current world + prompt to OpenAI. |
| 3️⃣ | `AiClient` calls the **Chat Completions API** using your key. |
| 4️⃣ | The model returns JSON with placement data. |
| 5️⃣ | `AiWorldManager` processes and spawns objects through `ProceduralObjectFactory`. |

All generated objects:
- Stay inside **terrain bounds**  
- Are **grounded to terrain height**  
- Avoid overlaps automatically  
- Scale and position based on prefab size  

---

## 🔍 Debugging

- 🟡 **Yellow wire box** → terrain bounds  
- 🔴 **Red sphere** → world center (AI coordinate origin)  
- 🪵 Console shows:
  - `🚀 Spawning ...` → object creation  
  - `⚠️ Could not fully resolve overlap ...` → retry warnings  

---

## 🧠 Prompt Tips

| Goal | Example |
|------|----------|
| Create small scene | “There is a cabin and some trees nearby.” |
| Add more detail | “Add rocks near the trees.” |
| Broader layout | “A forest surrounds the mountain.” |
| Decorations | “Add flowers and mushrooms near the forest.” |

Each new prompt updates the existing scene without resetting it.

---

## ⚙️ Requirements

- Unity **6.2 (6000.2.9f1)** or newer  
- **TextMeshPro** (included by default)  
- **Newtonsoft.Json**
- **OpenAI API key**  
- Internet connection  

---

## 🧾 License

MIT License — free to use, modify, and extend.  
Built for **AI-assisted procedural world generation in Unity 6.2** using **OpenAI GPT models**.

---

> 🧩 *“Describe the world — and let AI bring it to life.”*
