import { HistoryPage, historyLoader, revertAction } from "./HistoryPage";
import { memoryAction } from "./memoryAction";
import { MemoryPage, memoryLoader } from "./MemoryPage";
import { SearchPage, searchLoader } from "./SearchPage";
import { SubtopicPage, createMemoryAction, subtopicLoader } from "./SubtopicPage";
import { TrashPage, trashAction, trashLoader } from "./TrashPage";

export const memoryRoutes = [
  {
    path: "subtopicos/:subtopicId",
    element: <SubtopicPage />,
    loader: subtopicLoader,
    action: createMemoryAction,
  },
  {
    path: "memorias/:memoryId",
    element: <MemoryPage />,
    loader: memoryLoader,
    action: memoryAction,
  },
  {
    path: "memorias/:memoryId/historico",
    element: <HistoryPage />,
    loader: historyLoader,
    action: revertAction,
  },
  { path: "busca", element: <SearchPage />, loader: searchLoader },
  { path: "lixeira", element: <TrashPage />, loader: trashLoader, action: trashAction },
];
