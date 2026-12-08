import re
import json
from pathlib import Path

# Only canonical Roman numerals, following a word. Single letters are
# restricted to explicit contexts to avoid converting initials and abbreviations.
VALUES = dict(I=1,V=5,X=10,L=50,C=100,D=500,M=1000)
CANONICAL = re.compile(r"M{0,3}(?:CM|CD|D?C{0,3})(?:XC|XL|L?X{0,3})(?:IX|IV|V?I{0,3})$")
PATTERN = re.compile(r"(?<![\w-])([A-ZÄÖÜ][a-zäöüß]+)([ \t]+)([IVXLCDM]+)(?![\w-])")
SINGLE_CONTEXT = {"Aion", "Sektor", "Planet", "Kapitel", "Akt", "Deck", "Stufe", "Ebene", "Mark"}

def normalize(text, dictionary=None):
    def replace(m):
        name, space, roman = m.groups()
        if not CANONICAL.fullmatch(roman) or (len(roman)==1 and name not in SINGLE_CONTEXT):
            return m.group(0)
        nums = [VALUES[c] for c in roman]
        value = sum(-n if i+1<len(nums) and n<nums[i+1] else n for i,n in enumerate(nums))
        return name + space + str(value)
    text = PATTERN.sub(replace, text)
    if dictionary:
        pattern = re.compile(r"(?<!\w)(?:" + "|".join(re.escape(k) for k in sorted(dictionary,key=len,reverse=True)) + r")(?!\w)")
        text = pattern.sub(lambda m: dictionary[m.group(0)], text)
    return text
