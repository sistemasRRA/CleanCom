import { radius, space, useTheme } from '@cleancom/mobile-shared';
import { useRef, useState } from 'react';
import { type LayoutChangeEvent, Text, View } from 'react-native';
import Svg, { Path } from 'react-native-svg';

export type Signature = { width: number; height: number; strokes: number[][] };

/**
 * Signature pad: the invitado signs with a finger. Only the strokes (numbers) are sent; the API draws the image.
 */
export function Firma({ onChange, fill }: { onChange: (s: Signature | null) => void; /** Takes all the height it is given (full screen). */ fill?: boolean }) {
  const { colors } = useTheme();
  const [size, setSize] = useState({ width: 0, height: 0 });
  const [strokes, setStrokes] = useState<number[][]>([]);
  const current = useRef<number[] | null>(null);

  const publish = (next: number[][]) => {
    setStrokes(next);
    const { width, height } = size;
    onChange(next.some((s) => s.length >= 4) ? { width, height, strokes: next } : null);
  };

  // Publishing inside setState's updater would update the parent during render.
  const publishLater = (s: number[][]) => setTimeout(() => publish(s), 0);

  return (
    <View style={{ gap: space.xs, flex: fill ? 1 : undefined }}>
      <View
        onLayout={(e: LayoutChangeEvent) => {
          const next = { width: round(e.nativeEvent.layout.width), height: round(e.nativeEvent.layout.height) };
          // Turning the phone resizes the pad: strokes drawn on the old size would come out deformed.
          if (strokes.length > 0 && (next.width !== size.width || next.height !== size.height)) {
            setStrokes([]);
            onChange(null);
          }
          setSize(next);
        }}
        style={{ height: fill ? undefined : 180, flex: fill ? 1 : undefined, borderRadius: radius.md, borderWidth: 1, borderColor: colors.border, backgroundColor: '#ffffff', overflow: 'hidden' }}
        onStartShouldSetResponder={() => true}
        onMoveShouldSetResponder={() => true}
        // Keeps the scroll view from taking the gesture while signing.
        onResponderTerminationRequest={() => false}
        onResponderGrant={(e) => {
          const { locationX, locationY } = e.nativeEvent;
          current.current = [round(locationX), round(locationY)];
          setStrokes((s) => [...s, current.current!]);
        }}
        onResponderMove={(e) => {
          const { locationX, locationY } = e.nativeEvent;
          if (!current.current) return;
          current.current.push(round(locationX), round(locationY));
          setStrokes((s) => [...s.slice(0, -1), [...current.current!]]);
        }}
        onResponderRelease={() => {
          current.current = null;
          setStrokes((s) => {
            publishLater(s);
            return s;
          });
        }}
      >
        <Svg width="100%" height="100%">
          {strokes.map((s, i) => (
            <Path key={i} d={toPath(s)} stroke="#111111" strokeWidth={3} fill="none" strokeLinecap="round" strokeLinejoin="round" />
          ))}
        </Svg>
        {strokes.length === 0 && (
          <Text pointerEvents="none" style={{ position: 'absolute', bottom: space.sm, alignSelf: 'center', color: '#98a3b8' }}>
            Firma del invitado aquí
          </Text>
        )}
      </View>
      {strokes.length > 0 && (
        <Text onPress={() => publish([])} style={{ color: colors.brand, fontWeight: '600', alignSelf: 'flex-end', padding: space.xs }}>
          Borrar firma
        </Text>
      )}
    </View>
  );
}

const round = (n: number) => Math.round(n * 10) / 10;

function toPath(s: number[]) {
  let d = '';
  for (let i = 0; i + 1 < s.length; i += 2) d += `${i === 0 ? 'M' : 'L'}${s[i]} ${s[i + 1]} `;
  // A single tap still shows a dot.
  if (s.length === 2) d += `L${s[0] + 0.5} ${s[1] + 0.5}`;
  return d;
}
