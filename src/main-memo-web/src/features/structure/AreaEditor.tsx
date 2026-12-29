import type { Area } from "../../types/structure";
import { CreateNodeForm } from "./CreateNodeForm";
import { NodeEditor } from "./NodeEditor";
import { TopicEditor } from "./TopicEditor";

export function AreaEditor({ area }: { area: Area }) {
  return (
    <div className="card">
      <NodeEditor level="areas" id={area.id} name={area.name} />
      <div className="indent">
        {area.topics.map((topic) => (
          <TopicEditor key={topic.id} topic={topic} areaId={area.id} />
        ))}
        <CreateNodeForm level="topics" parent={area.id} label="Novo tópico" />
      </div>
    </div>
  );
}
