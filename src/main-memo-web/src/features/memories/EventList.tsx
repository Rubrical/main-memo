import { formatDateTime } from "../../shared/format";
import type { HistoryEvent } from "../../types/memory";

export function EventList({ events }: { events: HistoryEvent[] }) {
  return (
    <>
      <h3>Eventos</h3>
      <ul>
        {events.map((event, index) => (
          <li key={index}>
            {formatDateTime(event.at)}: {event.action}
            {event.relatedId && ` #${event.relatedId}`} · {event.actor ?? "rotina"}
            {event.client && ` via ${event.client}`}
          </li>
        ))}
      </ul>
    </>
  );
}
