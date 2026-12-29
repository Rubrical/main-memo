import type { Topic } from "../../types/structure";
import { CreateNodeForm } from "./CreateNodeForm";
import { NodeEditor } from "./NodeEditor";
import { useWorkspaceIndex } from "./useWorkspaceIndex";

export function TopicEditor({ topic, areaId }: { topic: Topic; areaId: number }) {
  const { areas } = useWorkspaceIndex();
  const areaOptions = areas.map((area) => ({ id: area.id, label: area.name }));
  const topicOptions = areas.flatMap((area) =>
    area.topics.map((other) => ({ id: other.id, label: `${area.name} / ${other.name}` })),
  );

  return (
    <div>
      <NodeEditor
        level="topics"
        id={topic.id}
        name={topic.name}
        parents={areaOptions}
        parentId={areaId}
      />
      <div className="indent">
        {topic.subtopics.map((subtopic) => (
          <NodeEditor
            key={subtopic.id}
            level="subtopics"
            id={subtopic.id}
            name={subtopic.name}
            parents={topicOptions}
            parentId={topic.id}
          />
        ))}
        <CreateNodeForm level="subtopics" parent={topic.id} label="Novo subtópico" />
      </div>
    </div>
  );
}
