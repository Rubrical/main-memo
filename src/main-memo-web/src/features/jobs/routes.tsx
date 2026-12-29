import { JobsPage, jobsAction, jobsLoader } from "./JobsPage";

export const jobRoutes = [
  { path: "jobs", element: <JobsPage />, loader: jobsLoader, action: jobsAction },
];
