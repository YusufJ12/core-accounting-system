"use client";

import { useSyncExternalStore } from "react";

const URL_QUERY_EVENT = "coreacc:url-query";

function subscribeUrlSearch(cb: () => void) {
  window.addEventListener("popstate", cb);
  window.addEventListener(URL_QUERY_EVENT, cb);
  return () => {
    window.removeEventListener("popstate", cb);
    window.removeEventListener(URL_QUERY_EVENT, cb);
  };
}

function getClientSearch(): string {
  return typeof window !== "undefined" ? window.location.search : "";
}

/** Static-export safe reactive reader for window.location.search (avoids Suspense crash on output: 'export'). */
export function useUrlSearch(): string {
  return useSyncExternalStore(subscribeUrlSearch, getClientSearch, () => "");
}

export function notifyUrlQueryChanged() {
  if (typeof window !== "undefined") {
    window.dispatchEvent(new Event(URL_QUERY_EVENT));
  }
}
