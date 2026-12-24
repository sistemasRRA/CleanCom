import { Reasons } from '../components/Reasons';
import { ParadaTypes } from '../components/ParadaTypes';
import { LineasServicio } from '../components/LineasServicio';
import { FormasPago } from '../components/FormasPago';

export function OtherCatalogs() {
  return (
    <div className="stack">
      <FormasPago />
      <Reasons />
      <ParadaTypes />
      <LineasServicio />
    </div>
  );
}
