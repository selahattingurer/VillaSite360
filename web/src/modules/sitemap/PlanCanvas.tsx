import { useRef, useState } from 'react';
import { Tooltip } from 'antd';
import { HolderOutlined, SettingOutlined } from '@ant-design/icons';
import type { SiteMapData, SitePlanObject, SiteMapRow, SiteMapUnit } from '../../types';
import { money } from '../../utils/format';
import { amenityByType, objectColor, withAlpha } from './catalog';

interface Props {
  data: SiteMapData;
  scale: number;
  editMode: boolean;
  selectedUnitId: number | null;
  matchIds: Set<number>;
  onSelectUnit: (unit: SiteMapUnit, row: SiteMapRow) => void;
  onMoveRow: (rowId: number, x: number, y: number) => void;
  onRowSettings: (row: SiteMapRow) => void;
  onSwapRows: (rowId: number, otherRowId: number) => void;
  onSelectObject: (object: SitePlanObject) => void;
  onMoveObject: (objectId: number, x: number, y: number) => void;
  onResizeObject: (objectId: number, width: number, height: number) => void;
  onRotateObject: (objectId: number, rotation: number) => void;
  onDropPalette: (type: string, x: number, y: number) => void;
}

function unitStatusClass(unit: SiteMapUnit) {
  if (!unit.villaId) return 'empty';
  if (unit.balance > 3000) return 'debt';
  if (unit.balance > 0.5) return 'low';
  return 'clear';
}

function unitTooltip(unit: SiteMapUnit) {
  if (!unit.villaId) {
    return <div style={{ fontSize: 12 }}>Boş yuva<br /><span style={{ opacity: 0.8 }}>Atama için tıklayın</span></div>;
  }
  return (
    <div style={{ fontSize: 12, lineHeight: 1.6 }}>
      <div style={{ fontWeight: 700, fontSize: 13 }}>Villa {unit.villaNo}</div>
      <div>{unit.blockName ?? 'Blok yok'}</div>
      <div style={{ opacity: 0.85 }}>Malik: {unit.ownerNames ?? 'Atanmamış'}</div>
      {unit.tenantName && <div style={{ opacity: 0.85 }}>Kiracı: {unit.tenantName}</div>}
      <div style={{ marginTop: 4, color: unit.balance > 0.5 ? '#fecaca' : '#bbf7d0', fontWeight: 600 }}>
        {unit.balance > 0.5 ? `Borç: ${money(unit.balance)}` : 'Borç yok'}
      </div>
      {unit.openDueCount > 0 && <div style={{ opacity: 0.8 }}>{unit.openDueCount} açık borç kaydı</div>}
    </div>
  );
}

interface DragObjectState {
  id: number;
  x: number;
  y: number;
  width: number;
  height: number;
  rotation: number;
}

export default function PlanCanvas({
  data, scale, editMode, selectedUnitId, matchIds, onSelectUnit, onMoveRow, onRowSettings, onSwapRows,
  onSelectObject, onMoveObject, onResizeObject, onRotateObject, onDropPalette,
}: Props) {
  const canvasRef = useRef<HTMLDivElement>(null);
  const [draggingRow, setDraggingRow] = useState<{ rowId: number; x: number; y: number } | null>(null);
  const [swapTargetId, setSwapTargetId] = useState<number | null>(null);
  const [draggingObject, setDraggingObject] = useState<DragObjectState | null>(null);
  const [draggingRotate, setDraggingRotate] = useState<{ id: number; rotation: number } | null>(null);

  const { plan } = data;
  const snap = (value: number) => plan.snapToGrid && plan.gridSize > 0
    ? Math.round(value / plan.gridSize) * plan.gridSize
    : Math.round(value);

  const rowRect = (row: SiteMapRow, x = row.x, y = row.y) => ({
    x, y, width: row.units.length * row.unitWidth, height: row.unitDepth,
  });

  const overlapArea = (a: { x: number; y: number; width: number; height: number },
    b: { x: number; y: number; width: number; height: number }) => {
    const left = Math.max(a.x, b.x);
    const right = Math.min(a.x + a.width, b.x + b.width);
    const top = Math.max(a.y, b.y);
    const bottom = Math.min(a.y + a.height, b.y + b.height);
    return right > left && bottom > top ? (right - left) * (bottom - top) : 0;
  };

  const startRowDrag = (row: SiteMapRow, event: React.PointerEvent) => {
    if (!editMode) return;
    event.preventDefault();
    event.stopPropagation();
    const startX = event.clientX;
    const startY = event.clientY;
    const originX = row.x;
    const originY = row.y;
    let targetId: number | null = null;
    setDraggingRow({ rowId: row.sitePlanRowId, x: originX, y: originY });

    const move = (ev: PointerEvent) => {
      const nextX = Math.max(0, snap(originX + (ev.clientX - startX) / scale));
      const nextY = Math.max(0, snap(originY + (ev.clientY - startY) / scale));
      setDraggingRow({ rowId: row.sitePlanRowId, x: nextX, y: nextY });

      const dragged = rowRect(row, nextX, nextY);
      let best: { id: number; area: number } | null = null;
      for (const other of data.rows) {
        if (other.sitePlanRowId === row.sitePlanRowId) continue;
        const area = overlapArea(dragged, rowRect(other));
        if (area > 0 && (!best || area > best.area)) best = { id: other.sitePlanRowId, area };
      }
      targetId = best?.id ?? null;
      setSwapTargetId(targetId);
    };

    const up = (ev: PointerEvent) => {
      window.removeEventListener('pointermove', move);
      const nextX = Math.max(0, snap(originX + (ev.clientX - startX) / scale));
      const nextY = Math.max(0, snap(originY + (ev.clientY - startY) / scale));
      setDraggingRow(null);
      setSwapTargetId(null);
      if (targetId) onSwapRows(row.sitePlanRowId, targetId);
      else onMoveRow(row.sitePlanRowId, nextX, nextY);
    };
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up, { once: true });
  };

  const startObjectDrag = (object: SitePlanObject, event: React.PointerEvent) => {
    if (!editMode) return;
    event.preventDefault();
    event.stopPropagation();
    const startX = event.clientX;
    const startY = event.clientY;
    const originX = object.x;
    const originY = object.y;
    let moved = false;

    const move = (ev: PointerEvent) => {
      if (Math.abs(ev.clientX - startX) + Math.abs(ev.clientY - startY) > 3) moved = true;
      setDraggingObject({
        id: object.sitePlanObjectId,
        x: Math.max(0, snap(originX + (ev.clientX - startX) / scale)),
        y: Math.max(0, snap(originY + (ev.clientY - startY) / scale)),
        width: object.width,
        height: object.height,
        rotation: object.rotation,
      });
    };
    const up = (ev: PointerEvent) => {
      window.removeEventListener('pointermove', move);
      setDraggingObject(null);
      if (!moved) {
        onSelectObject(object);
        return;
      }
      const nextX = Math.max(0, snap(originX + (ev.clientX - startX) / scale));
      const nextY = Math.max(0, snap(originY + (ev.clientY - startY) / scale));
      onMoveObject(object.sitePlanObjectId, nextX, nextY);
    };
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up, { once: true });
  };

  const startObjectResize = (object: SitePlanObject, event: React.PointerEvent) => {
    if (!editMode) return;
    event.preventDefault();
    event.stopPropagation();
    const startX = event.clientX;
    const startY = event.clientY;
    const originWidth = object.width;
    const originHeight = object.height;

    const move = (ev: PointerEvent) => {
      setDraggingObject({
        id: object.sitePlanObjectId,
        x: object.x,
        y: object.y,
        width: Math.max(50, snap(originWidth + (ev.clientX - startX) / scale)),
        height: Math.max(36, snap(originHeight + (ev.clientY - startY) / scale)),
        rotation: object.rotation,
      });
    };
    const up = (ev: PointerEvent) => {
      window.removeEventListener('pointermove', move);
      const width = Math.max(50, snap(originWidth + (ev.clientX - startX) / scale));
      const height = Math.max(36, snap(originHeight + (ev.clientY - startY) / scale));
      setDraggingObject(null);
      onResizeObject(object.sitePlanObjectId, width, height);
    };
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up, { once: true });
  };

  const startObjectRotate = (object: SitePlanObject, event: React.PointerEvent) => {
    if (!editMode) return;
    event.preventDefault();
    event.stopPropagation();
    const centerX = object.x + object.width / 2;
    const centerY = object.y + object.height / 2;
    const rect = canvasRef.current?.getBoundingClientRect();
    if (!rect) return;

    const compute = (ev: PointerEvent) => {
      const planX = (ev.clientX - rect.left) / scale;
      const planY = (ev.clientY - rect.top) / scale;
      const angle = Math.atan2(planY - centerY, planX - centerX) * (180 / Math.PI) + 90;
      const normalized = Math.round(((angle + 180) % 360 + 360) % 360 - 180);
      return Math.round(normalized / 15) * 15;
    };

    const move = (ev: PointerEvent) => {
      setDraggingRotate({ id: object.sitePlanObjectId, rotation: compute(ev) });
    };
    const up = (ev: PointerEvent) => {
      window.removeEventListener('pointermove', move);
      const rotation = compute(ev);
      setDraggingRotate(null);
      onRotateObject(object.sitePlanObjectId, rotation);
    };
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up, { once: true });
  };

  const handleDrop = (event: React.DragEvent) => {
    if (!editMode) return;
    const type = event.dataTransfer.getData('application/x-villasite360');
    if (!type) return;
    event.preventDefault();
    const rect = canvasRef.current?.getBoundingClientRect();
    if (!rect) return;
    const x = Math.max(0, snap((event.clientX - rect.left) / scale));
    const y = Math.max(0, snap((event.clientY - rect.top) / scale));
    onDropPalette(type, x, y);
  };

  return (
    <div
      ref={canvasRef}
      className="plan-canvas"
      style={{ width: plan.width, height: plan.height }}
      data-edit={editMode ? 'true' : 'false'}
      onDragOver={(event) => {
        if (editMode) event.preventDefault();
      }}
      onDrop={handleDrop}
    >
      <PlanBackdrop mode={plan.backgroundMode} width={plan.width} height={plan.height} />

      {plan.showGrid && plan.gridSize > 0 && (
        <div
          className="plan-grid"
          style={{
            backgroundSize: `${plan.gridSize}px ${plan.gridSize}px`,
            opacity: editMode ? 0.9 : 0.35,
          }}
        />
      )}

      {data.objects.map((object) => {
        const amenity = amenityByType(object.objectType);
        const color = objectColor(object.objectType, object.color);
        const dragging = draggingObject?.id === object.sitePlanObjectId ? draggingObject : null;
        const x = dragging?.x ?? object.x;
        const y = dragging?.y ?? object.y;
        const width = dragging?.width ?? object.width;
        const height = dragging?.height ?? object.height;
        const rotation = draggingRotate?.id === object.sitePlanObjectId
          ? draggingRotate.rotation
          : dragging?.rotation ?? object.rotation;

        return (
          <div
            key={object.sitePlanObjectId}
            className={`plan-object ${editMode ? 'editable' : ''}`}
            title={object.notes ?? `${object.name} · ${amenity.label}`}
            style={{
              left: x, top: y, width, height,
              background: `linear-gradient(180deg, ${withAlpha(color, '33')}, ${withAlpha(color, '14')})`,
              borderColor: withAlpha(color, '99'),
              transform: `rotate(${rotation}deg)`,
              zIndex: dragging || draggingRotate ? 12 : 3,
            }}
            onPointerDown={(event) => startObjectDrag(object, event)}
          >
            <div className="plan-object-body">
              <span className="plan-object-emoji">{amenity.emoji}</span>
              <div className="plan-object-text">
                <div className="plan-object-name">{object.name}</div>
                {object.name.trim().toLocaleLowerCase('tr') !== amenity.label.toLocaleLowerCase('tr') && (
                  <div className="plan-object-type" style={{ color }}>{amenity.label}</div>
                )}
              </div>
            </div>
            {editMode && (
              <>
                <span
                  className="plan-object-rotate"
                  title="Döndür"
                  onPointerDown={(event) => startObjectRotate(object, event)}
                />
                <span
                  className="plan-object-resize"
                  title="Boyutlandır"
                  onPointerDown={(event) => startObjectResize(object, event)}
                />
              </>
            )}
          </div>
        );
      })}

      {data.rows.map((row) => {
        const rowX = draggingRow?.rowId === row.sitePlanRowId ? draggingRow.x : row.x;
        const rowY = draggingRow?.rowId === row.sitePlanRowId ? draggingRow.y : row.y;
        const stripWidth = row.units.length * row.unitWidth;
        const isSwapTarget = swapTargetId === row.sitePlanRowId;

        return (
          <div
            key={row.sitePlanRowId}
            style={{
              position: 'absolute',
              left: rowX,
              top: rowY,
              transform: `rotate(${row.rotation}deg)`,
              transformOrigin: 'center center',
              zIndex: draggingRow?.rowId === row.sitePlanRowId ? 20 : 5,
            }}
          >
            <div className="house-row-label" style={{ width: Math.max(stripWidth, 150) }}>
              {editMode && (
                <span
                  className="row-drag-handle"
                  onPointerDown={(event) => startRowDrag(row, event)}
                  title="Sırayı taşı / başka bina ile yer değiştir"
                >
                  <HolderOutlined />
                </span>
              )}
              <span className="row-label-text" title={row.name}>{row.name}</span>
              <span className="row-label-count">{row.units.length} ev</span>
              {editMode && (
                <button
                  type="button"
                  className="row-settings-btn"
                  onPointerDown={(event) => event.stopPropagation()}
                  onClick={() => onRowSettings(row)}
                  title="Sıra ayarları"
                >
                  <SettingOutlined />
                </button>
              )}
            </div>

            <div
              className={`house-strip ${isSwapTarget ? 'swap-target' : ''}`}
              style={{ width: stripWidth, height: row.unitDepth }}
            >
              {row.units.map((unit) => (
                <Tooltip key={unit.sitePlanUnitId} title={unitTooltip(unit)} mouseEnterDelay={0.15}>
                  <button
                    type="button"
                    className={[
                      'house-unit',
                      unitStatusClass(unit),
                      selectedUnitId === unit.sitePlanUnitId ? 'selected' : '',
                      matchIds.has(unit.sitePlanUnitId) ? 'matched' : '',
                      unit.isOccupied ? 'occupied' : '',
                    ].filter(Boolean).join(' ')}
                    style={{ width: row.unitWidth, height: row.unitDepth }}
                    onClick={() => onSelectUnit(unit, row)}
                  >
                    {plan.showUnitLabels && (
                      <span className="house-no">{unit.label ?? unit.villaNo ?? unit.sequence}</span>
                    )}
                  </button>
                </Tooltip>
              ))}
            </div>
          </div>
        );
      })}
    </div>
  );
}

function PlanBackdrop({ mode, width, height }: { mode: string; width: number; height: number }) {
  if (mode === 'Satellite') {
    return (
      <div className="plan-backdrop satellite">
        <img src="/site-plan.png" alt="Site uydu görünümü" draggable={false} />
        <div className="satellite-tint" />
      </div>
    );
  }

  return (
    <svg className="plan-backdrop" viewBox={`0 0 ${width} ${height}`} preserveAspectRatio="none">
      <defs>
        <linearGradient id="lawnGrad" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0%" stopColor="#ecf6ec" />
          <stop offset="100%" stopColor="#dcecdf" />
        </linearGradient>
        <pattern id="grassDots" width="26" height="26" patternUnits="userSpaceOnUse">
          <circle cx="4" cy="4" r="1.1" fill="#b7d6bd" opacity="0.55" />
        </pattern>
      </defs>

      <rect width={width} height={height} fill="url(#lawnGrad)" />
      <rect width={width} height={height} fill="url(#grassDots)" opacity="0.5" />

      <rect x="0" y="0" width={width} height="34" fill="#f2f1ea" />
      <line x1="0" y1="17" x2={width} y2="17" stroke="#d6d3c8" strokeWidth="2" strokeDasharray="18 14" />
      <rect x="0" y={height - 58} width={width} height="58" fill="#f2f1ea" />
      <line x1="0" y1={height - 29} x2={width} y2={height - 29} stroke="#d6d3c8" strokeWidth="2" strokeDasharray="18 14" />
      <rect x={width - 58} y="34" width="58" height={height - 92} fill="#f4f3ec" opacity="0.85" />

      <rect x="10" y="40" width={width - 74} height={height - 104} rx="26" fill="none"
        stroke="#9db8a1" strokeWidth="2.5" strokeDasharray="10 7" />

      <rect x={width / 2 - 26} y="46" width="52" height={height - 116} fill="#f7f6ef" opacity="0.9" />
      <line x1={width / 2} y1="50" x2={width / 2} y2={height - 74} stroke="#ddd9cd" strokeWidth="2" strokeDasharray="12 10" />

      <g>
        <rect x={width / 2 - 46} y={height - 64} width="92" height="26" rx="8" fill="#0f766e" opacity="0.85" />
        <text x={width / 2} y={height - 46} textAnchor="middle" fontSize="11" fill="#ecfdf5" fontWeight="700">GİRİŞ</text>
      </g>

      {Array.from({ length: 26 }).map((_, index) => {
        const seedX = (index * 149 + 73) % (width - 140) + 70;
        const seedY = 70 + ((index * 233 + 41) % (height - 240));
        return <circle key={index} cx={seedX} cy={seedY} r={4 + (index % 3)} fill="#9ec9a5" opacity="0.55" />;
      })}

      <text x="26" y="60" fontSize="11" fill="#7d9483" fontWeight="700">VillaSite360 · Parametrik Vaziyet Planı</text>
    </svg>
  );
}
