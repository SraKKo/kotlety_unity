# Postacie etapów — pochodzenie i przygotowanie

Modele pochodzą z lokalnej paczki **Free Characters**, autor **Katcho**. Dołączony `Assets/ItchAssets/Free_Character/License.txt` udostępnia zawartość na licencji **CC0**, także do projektów komercyjnych. Oryginały zachowano bez zmian.

| W grze | Oryginał | Tekstura | Animacje z paczki |
|---|---|---|---|
| Butcher / handlarz bronią | Hehe/JohnDoe.blend | Hehe/paintSkin03.png | idle, walk, punch → attack, downfall → death |
| Pimp / handlarz ulepszeniami | Dizzy/pimp_4exp.blend | Dizzy/pimp_x512_i24.png | idle, walk, attack, death |
| Trashy / punkt kontrolny | Mr_Trash/trash.blend | Mr_Trash/mr_trash_x256.png | trash_mode → idle, trash_walk → walk, trash_attack01 → attack, trash_knockout → death |
| Mr. Piggy / boss | mr_piggy/Piggy.blend | mr_piggy/mr_piggy_x256.png | piggy_idle → idle, piggy_walk → walk, piggy_attack01 → attack, piggy_attack02 → slam, piggy_guard → guard, piggy_knockout → death |

Eksporty FBX w `Assets/Resources/StageCharacters/` zawierają siatki, szkielety oraz oryginalne animacje szkieletowe. Nie korzystają z pobranych animacji Mixamo. Oryginalna pojedyncza klatka `trash_mode` została przedłużona do statycznego klipu idle o długości jednej sekundy; nie jest to nowa animacja ruchu.

Tekstury zachowują filtrowanie Point, bez mipmap i kompresji. Materiały są matowe, oświetlane, z oryginalną paletą. Warianty Trashy są kolorowane przez instancyjny MaterialPropertyBlock, co zachowuje wspólne materiały i nie modyfikuje źródeł.

Odtwarzalny eksport: `blender --background --python Tools/Art/stage_characters.py`. Raport liczby kości, trójkątów i zakresów klipów: `Tools/Art/stage-characters.json`. `StageCharacterVisual.Create` stawia stopy modelu na początku układu rodzica i skaluje go do wysokości podanej w lokalnych jednostkach rodzica. `Animate` obsługuje klucze idle, walk, attack, death oraz slam/guard dla bossa.
