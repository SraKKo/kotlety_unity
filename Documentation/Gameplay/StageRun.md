# Podejście etapowe

Nowy przebieg rozgrywki działa w scenach **Osiedle Żelazna** (`PostSovietDistrict`) i **Arena progresji** (`ProgressionArena`). Główny przycisk **Graj** uruchamia Osiedle Żelazna z nową rozgrywką etapową. Arenę progresji można wybrać osobno w menu lub uruchomić scenę bezpośrednio w edytorze. Przycisk **Poziom z Godota** otwiera oryginalny poziom `Level001`. Pozostałe mapy zachowują dotychczasowy przebieg i sklep pod B.

## Klasa i startowa broń

W menu głównym wybierz klasę z panelu po lewej. Wybór jest zapamiętywany i obowiązuje także przy uruchomieniu sceny bezpośrednio w edytorze. Domyślna klasa to Base.

| Klasa | Startowa broń dystansowa |
| --- | --- |
| Base | Schabowy |
| Ninja | Chrupiąca |
| Rybak | Ryba / łosoś |

Patelnia jest dostępna każdej klasie. Pozostałe bronie trzeba zdobyć lub kupić; rozpoczęcie etapu nie rozdaje już całego arsenału. Zakupione bronie nie znikają przy przejściu do kolejnego etapu.

## NPC przy starcie

Rzeźnik losuje miejsce spośród obiektów **ButcherSpawn**, a Pimp spośród **PimpSpawn**, dodanych na mapie w Unity. Nazwy mogą się powtarzać; duplikaty z dopiskiem `(1)` itd. także działają. Pierwsze losowanie następuje na początku etapu, kolejne przy rozpoczęciu fal **2, 4, 6…**. Każdy handlarz ma niezależnie **25% szans nieobecności** do następnego losowania. Jeśli istnieje inne wolne miejsce, NPC nie powtarza poprzedniego punktu. Zablokowane miejsca są pomijane. Na mapach bez tych punktów pozostaje losowanie w pobliżu gracza. Szansę nieobecności ustawia pole `absenceChance` komponentu `MerchantMigration`.

Podejdź, spójrz na NPC i naciśnij **F**. Rozmowa pauzuje grę, a **F** lub **Esc** zamyka okno.

- **Rzeźnik** używa modelu Hehe ze skórką `paintSkin03`. Sprzedaje Schabowego (20 pkt), Chrupiącą (25 pkt), Mielonego (30 pkt) i Rybę (30 pkt). Broń posiadana jest oznaczona i nie można kupić jej ponownie. Zakup od razu wybiera nową broń.
- **Pimp** oferuje trzy różne, losowe ulepszenia broni, które gracz może jeszcze zdobyć. Oferta obejmuje ulepszenia wszystkich broni, również jeszcze nieposiadanych; nazwa broni jest widoczna na karcie. Zakup nadaje efekt ulepszenia, a samą broń trzeba osobno kupić lub zdobyć. Cenę zwiększają posiadane stosy danego ulepszenia. Zamknięcie i ponowne otwarcie rozmowy zachowuje ofertę; oferta zmienia się po zakupie lub wraz z początkiem kolejnej fali.

Sklep z ulepszeniami ogólnymi otwiera się po awansie i pozostaje dostępny pod **B**, również w nowych etapach. Awans zatrzymuje grę i pokazuje punkty lecące do gracza przed pojawieniem się kart sklepu. Ręczne otwarcie B nie zbiera punktów z mapy. Pimp jest osobnym sprzedawcą ulepszeń broni; nie oferuje ulepszeń ogólnych.

## Fale i punkty kontrolne

Po krótkim przygotowaniu zaczynają się fale. Po usunięciu wszystkich przeciwników jest przerwa, gracz odzyskuje trochę zdrowia i nadchodzi kolejna fala. Liczebność oraz trudność rosną wraz z falą, etapem i czasem podejścia. Od drugiej fali pojawiają się przeciwnicy z atakami obszarowymi; kolejne fale dodają Bombiarzy i ostrzał moździerzowy. Ostrzeżenia na ziemi pozwalają wyjść z obszaru ataku przed trafieniem. Przeciwnicy, w tym boss i strzelcy, mają jasny kremowy obrys ułatwiający odróżnienie ich od tła; ściany go zasłaniają. Podczas slide gracz przejeżdża przez przeciwników, ale nadal zderza się ze ścianami.

Na początku etapu pojawia się jedna skrzynia, a co trzy ukończone fale kolejna. Jeśli chwilowo brakuje bezpiecznego miejsca, nagroda czeka na ponowną próbę pojawienia się. Na mapie mogą być najwyżej trzy nieotwarte skrzynie; kolejka przechowuje tylko jedną zaległą nagrodę, więc opróżnienie mapy nie wywoła serii nowych skrzynek. Pojawienie podkreśla krótki złoty błysk, rozchodzący się krąg, kanciaste iskry i animacja modelu.

Skrzynię otwiera się klawiszem F. Losuje **jedną** nagrodę: brakującą broń albo ulepszenie broni (po 50% szans na kategorię, kiedy obie mają dostępne nagrody). Posiadane bronie i ulepszenia ogólne nie trafiają do puli. Samo ulepszenie nie odblokowuje darmowej broni.

Od **drugiej fali** pojawiają się losowe punkty kontrolne z modelem **Trashy**; późniejsze fale mogą wygenerować dwa punkty. Model punktu unosi się około 35 cm nad ziemią, lekko kołysze i powoli obraca. Krąg pozostaje na podłożu. Strefa ma **14 metrów średnicy**. Stań wewnątrz zaznaczonego kręgu na około **5 sekund**, aby go przejąć. Wyjście z kręgu stopniowo zmniejsza postęp. Przejmowanie z dachu nad punktem nie działa.

| Kolor | Czasowy bonus |
| --- | --- |
| Niebieski | Szybkość ataku |
| Czerwony | Obrażenia |
| Fioletowy | Szybszy ruch, wyższy skok i jetpack bez zużycia paliwa |
| Żółty | Mnożnik punktów wypadających z przeciwników |

Siła efektów, ich oprawa i czas działania rosną wraz z czasem podejścia. Bonus trwa od **25 do 60 sekund**; jego licznik zatrzymuje się podczas pauzy i handlu. Ponowne przejęcie danego koloru odnawia efekt, zamiast trwale zmieniać statystyki. Cztery różne kolory mogą działać równocześnie. HUD pokazuje pozostały czas każdego aktywnego bonusu.

## Mr. Piggy i dalsza gra

Po oczyszczeniu **piątej fali** pojawia się boss **Mr. Piggy**. Po jego pokonaniu gra pauzuje i przedstawia dwie opcje:

1. **Farmię dalej** — na tej samej mapie wracają fale, których trudność nadal rośnie. Przy zielonym kręgu pozostawionym po bossie można nacisnąć F i wrócić do decyzji o przejściu dalej.
2. **Następny etap** — gracz przenosi ekwipunek, ulepszenia, zebrane punkty, XP, pierogi oraz pozostały czas aktywnych bonusów. Zdrowie regeneruje się o 30, do aktualnego maksimum. Niepodniesione punkty zostają na poprzedniej mapie.

Obecnie kolejne etapy przełączają dwie gotowe mapy w cyklu: **Osiedle Żelazna → Arena progresji → Osiedle Żelazna**. Numer etapu i czas całego podejścia rosną, więc powrót na znaną mapę oznacza trudniejszych przeciwników. Nie są to jeszcze odrębne, nowe lokacje dla każdego etapu.

Restart lub powrót do menu kończy podejście i usuwa jego stan. Zapamiętany wybór klasy pozostaje.

Modele i pochodzenie ich animacji opisuje [StageCharacters.md](../Art/StageCharacters.md).


## Komendy debugowania

Konsolę otwiera klawisz tyldy (~). Wpisz komendę i zatwierdź Enterem.

- `debug 1` — uzupełnij ogólne statystyki do pięciu stosów; pojedyncze efekty zachowują normalny limit.
- `debug 2` — odblokuj wszystkie bronie, zachowując aktualnie wybraną.
- `debug 3` — odblokuj każde ulepszenie przynajmniej raz, bez dodatkowego nadawania broni.

Ponowne wpisanie komend nie nabija kolejnych stosów. Wyższe posiadane poziomy pozostają zachowane.
