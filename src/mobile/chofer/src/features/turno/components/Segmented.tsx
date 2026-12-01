import { radius, space, touch, useTheme } from '@cleancom/mobile-shared';
import { Pressable, Text, View } from 'react-native';
import Ionicons from '@expo/vector-icons/Ionicons';

export type SegmentedOption<T extends string> = { key: T; label: string; icon: keyof typeof Ionicons.glyphMap };

/** Two or three options side by side, one selected (Lista / Mapa on the phone). */
export function Segmented<T extends string>({ options, value, onChange }: { options: SegmentedOption<T>[]; value: T; onChange: (v: T) => void }) {
  const { colors } = useTheme();
  return (
    <View
      accessibilityRole="tablist"
      style={{ flexDirection: 'row', padding: 4, gap: 4, borderRadius: radius.md, backgroundColor: colors.surface2, borderWidth: 1, borderColor: colors.border }}
    >
      {options.map((o) => {
        const selected = o.key === value;
        return (
          <Pressable
            key={o.key}
            accessibilityRole="tab"
            accessibilityState={{ selected }}
            onPress={() => onChange(o.key)}
            style={{
              flex: 1,
              minHeight: touch - 4,
              flexDirection: 'row',
              alignItems: 'center',
              justifyContent: 'center',
              gap: space.sm,
              borderRadius: radius.sm,
              backgroundColor: selected ? colors.surface : 'transparent',
            }}
          >
            <Ionicons name={o.icon} size={18} color={selected ? colors.brand : colors.textMuted} />
            <Text style={{ color: selected ? colors.text : colors.textMuted, fontWeight: '700' }}>{o.label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}
