import { Link, NavLink, useParams } from "react-router";
import { SearchBox } from "./SearchBox";
import { useWorkspaceIndex } from "./useWorkspaceIndex";

export function Sidebar() {
  const { areas } = useWorkspaceIndex();
  const base = `/workspaces/${useParams().workspaceId}`;

  return (
    <aside>
      <SearchBox />
      <p>
        <Link to={base}>Estrutura</Link> · <Link to={`${base}/lixeira`}>Lixeira</Link>
      </p>
      {areas.map((area) => (
        <section key={area.id}>
          <h3>{area.name}</h3>
          {area.topics.map((topic) => (
            <div key={topic.id}>
              <h4>{topic.name}</h4>
              <ul>
                {topic.subtopics.map((subtopic) => (
                  <li key={subtopic.id}>
                    <NavLink to={`${base}/subtopicos/${subtopic.id}`}>{subtopic.name}</NavLink>{" "}
                    <small>{subtopic.memories}</small>
                  </li>
                ))}
              </ul>
            </div>
          ))}
        </section>
      ))}
    </aside>
  );
}
