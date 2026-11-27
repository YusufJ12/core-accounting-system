import { idDict } from "./id";
import { zhDict } from "./zh";
import type { Language } from "@/types/accounting";

export const dictionaries = {
  id: idDict,
  zh: zhDict,
};

export function getDictionary(lang: Language) {
  return lang === "zh" ? dictionaries.zh : dictionaries.id;
}
