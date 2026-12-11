## 1. Întrebarea

6 · Ce strategie de încărcare EF Core scalează la 10.000 de cărți? (măsuri: timp în ms și număr de interogări SQL)

## 2. Rezultatele

**Datele:** 10.040 de cărți (10.000 din `carti_10000.csv` + 40 din seed), cu 0-4 comenzi generate pentru fiecare carte (seed fix 42) și 20 de edituri. SQL Server LocalDB.

**Metoda:** pentru fiecare configurație se încarcă toate cărțile (`AsNoTracking`), mai întâi o rulare de încălzire care nu se numără, apoi media a 5 rulări. Timpul se măsoară cu `Stopwatch`, iar numărul de interogări cu un interceptor EF Core (`QueryCounter`). Am făcut două serii de măsurători, pe aceeași bază de date.

| Configurația | Descriere | Timp (ms), seria 1 | Timp (ms), seria 2 | Interogări SQL |
|-|-|-|-|-|
| C1 (referința) | `Include` pe Author, Genre, Orders, Publishers, o singură interogare | 24.231,3 (*) | 450,6 | 1 |
| C2 | proiecție `Select` (titlu, autor, gen, preț, numărul de comenzi) | 46,6 | 50,6 | 1 |
| C3 | ca C1, cu `AsSplitQuery()` | 431,7 | 406,2 | 3 |

(*) Valoarea din seria 1 la C1 este o abatere pe care nu am putut-o explica: în seria 2, pe aceeași bază, C1 a dat 450,6 ms, iar măsurătorile făcute mai devreme pe o stare anterioară a bazei (C1 ≈ 490-498 ms, C2 ≈ 79-116 ms, C3 ≈ 400-421 ms) au dat același clasament. Am păstrat valoarea în tabel, nu am eliminat-o.

## 3. Concluzia și implementarea

* Configurația aleasă: **C2 (`Select`)** · de ce: este de aproximativ 8-9 ori mai rapidă decât C1 și C3 (≈ 47-51 ms față de ≈ 406-451 ms), cu o singură interogare, pentru că aduce doar coloanele afișate în listă, iar numărul de comenzi este calculat de SQL. C3 este cu ~10% mai rapidă decât C1 în seria 2 (406 față de 451 ms), deși trimite 3 interogări în loc de una, pentru că evită repetarea rândului cărții pentru fiecare comandă din interogarea unică. Limită: C2 nu încarcă entitățile complete cu colecțiile lor; dacă ar fi nevoie de ele, aș alege C3.
* Observații suplimentare:
  * Sortarea după titlu din lista aplicației a scăzut de la ~25 s la ~28 ms după adăugarea unui index pe `Title` (și limitarea lungimii la 200 de caractere).
  * După aplicarea migrărilor peste o bază deja populată cu cele 10.000 de cărți, mai multe interogări au devenit foarte lente (30+ s, iar încărcarea completă cu `Include` a dat timeout). După ce am șters și recreat baza de date de la zero, cu schema finală, toate au revenit la valori normale (lista implicită ≈ 77-339 ms, sortarea după autor ≈ 40-57 ms). Nu am stabilit cauza exactă a încetinelii.
* Unde este implementată în aplicație: lista de cărți (`/Books`) folosește C2 și afișează sub tabel timpul de încărcare și numărul de interogări (`Controllers/BooksController.cs`, metoda `Index`, și `Views/Books/Index.cshtml`). Compararea celor 3 configurații: `Data/BookLoader.cs` (include `QueryCounter`) și pagina `/Books/Benchmark`. Importul datelor: `Data/BulkImport.cs`. Configurarea serviciilor: `Program.cs`.

## 4. Folosirea AI

* Instrumente folosite: Claude (Anthropic)
* La ce pași:
  * înțelegerea cerinței și alegerea configurațiilor
  * încărcarea și măsurarea celor 3 configurații (`BookLoader.cs`, `QueryCounter`)
  * depanarea încetinelii bazei de date
  * interpretarea rezultatelor și redactarea raportului