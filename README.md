# 🚦 CrossingDog 

**CrossingDog — v0.2.0** développé sous Unity (C#) par **OnFrames**.

### Jouer en ligne
La version navigateur (WebGL) est disponible directement sur itch.io : [onframes.itch.io](https://onframes.itch.io)

### Note de version
Il s'agit d'un prototype technique en cours de développement (sans menu ni habillage sonore définitif).


---

### 🎮 Gameplay & Contrôles

| Touche | Action |
| :--- | :--- |
| **`Z` / `Q` / `S` / `D`** / **Flèches** ou **Tactile**| Déplacer le joueur |

---

### 🛠️ Ce que ce prototype met en pratique (C# / Unity)

### Fonctionnalités incluses
- **Déplacement sur grille :** mouvement case par case en 3D sur la route et les zones sûres.
- **Contrôles PC & Mobile :** prise en charge des flèches directionnelles au clavier et des swipes tactiles sur écran mobile.
- **Génération dynamique de trafic :** apparition de voitures sur plusieurs voies avec intervalles aléatoires et anti-répétition de voie consécutive.
- **Collisions & boucle de test :** détection d'impact avec les véhicules et réinitialisation automatique au point de départ (ainsi qu'à l'arrivée de l'autre côté).
- **Cadrage adaptatif :** limitation horizontale calculée selon les bords visibles de la caméra pour rester jouable sur différents ratios d'écran.

---

### 🚀 Tester ou ouvrir le projet

* **Jouer directement (Windows) :** Télécharge la dernière version compilée dans l'onglet [**Releases**](../../releases) à droite, décompresse le `.zip` et lance `Crossing.exe`.
* **Ouvrir dans Unity :**
  1. Clone ce dépôt :
     ```bash
     git clone (https://github.com/onframes/Unity-3D-Crossy-Road-Prototype.git)
     ```
  2. Ouvre le dossier via **Unity Hub** (testé sous **Unity 6**).

---

### 📌 Pistes d'amélioration (Roadmap)

- [ ] Ajouter des effets sonores (circulation, collision, déplacement)
- [ ] Varier la vitesse et le type d'obstacles par voie

---

*Développé par **ONFRAMES** — [YouTube](https://www.youtube.com/@onframesdev) · [itch.io](https://onframes.itch.io)*
