export const listKey = ['unidades'] as const;

export const detailKey = (id: number) => ['unidades', id] as const;

export const rulesKey = ['avisos-flota'] as const;

export const checklistsKey = (id: number) => ['unidades', id, 'checklists'] as const;
