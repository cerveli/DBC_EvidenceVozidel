-- Spusťte v databázi DBC_EvidenceVozidel nebo DBC_EvidenceVozidel_Ukazka.

-- 1. Která vozidla právě parkují? Nejdelší pobyt je nahoře.
SELECT v.spz AS [SPZ], t.nazev_typu AS [Kategorie], p.cas_prijezdu AS [Příjezd]
FROM dbo.PARKOVANI AS p
JOIN dbo.VOZIDLO AS v ON v.id_vozidla = p.id_vozidla
JOIN dbo.TYP_MISTA AS t ON t.id_typu_mista = p.id_typu_mista
WHERE p.cas_odjezdu IS NULL
ORDER BY p.cas_prijezdu, v.spz;

-- 2. Kolik míst zbývá v každé kategorii? LEFT JOIN zachová i prázdné kategorie.
SELECT t.nazev_typu AS [Kategorie], t.pocet_mist AS [Kapacita],
       COUNT(p.id_parkovani) AS [Obsazeno],
       t.pocet_mist - COUNT(p.id_parkovani) AS [Volno]
FROM dbo.TYP_MISTA AS t
LEFT JOIN dbo.PARKOVANI AS p
  ON p.id_typu_mista = t.id_typu_mista AND p.cas_odjezdu IS NULL
GROUP BY t.id_typu_mista, t.nazev_typu, t.pocet_mist
ORDER BY t.id_typu_mista;
