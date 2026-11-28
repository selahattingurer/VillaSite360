import { useEffect, useMemo, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import {
  Alert, Button, Card, Col, Divider, Drawer, Form, Input, InputNumber, Modal, Row, Select, Space, Statistic,
  Switch, Tag, Tooltip, message,
} from 'antd';
import {
  ApartmentOutlined, AimOutlined, AppstoreAddOutlined, CompressOutlined, CopyOutlined, DeleteOutlined, EditOutlined, FullscreenOutlined,
  EnvironmentOutlined, PlusOutlined, ReloadOutlined, SettingOutlined, UserOutlined,
  WalletOutlined, ZoomInOutlined, ZoomOutOutlined,
} from '@ant-design/icons';
import { useNavigate } from 'react-router-dom';
import { siteMapApi, villaApi } from '../../services/api';
import { getErrorMessage } from '../../services/apiClient';
import { PageHeader } from '../../components/ui';
import { money, number, villaStatusLabels } from '../../utils/format';
import type { SitePlanObject, SiteMapRow, SiteMapUnit } from '../../types';
import { useAuth } from '../../hooks/useAuth';
import PlanCanvas from './PlanCanvas';
import NewCollectionModal from '../collections/NewCollectionModal';
import { AMENITIES, PALETTE, amenityByType, blockNameAt, paletteByType, paletteGroups } from './catalog';

interface RowEditorState {
  mode: 'create' | 'edit';
  row?: SiteMapRow;
}

interface BlockDraft {
  name: string;
  buildings: number;
}

export default function SiteMapPage() {
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const { hasPermission } = useAuth();
  const canEdit = hasPermission('villas.write');
  const [messageApi, contextHolder] = message.useMessage();

  const [editMode, setEditMode] = useState(false);
  const [zoom, setZoom] = useState(1);
  const [selectedUnitId, setSelectedUnitId] = useState<number | null>(null);
  const [rowEditor, setRowEditor] = useState<RowEditorState | null>(null);
  const [objectEditor, setObjectEditor] = useState<{ mode: 'create' | 'edit'; object?: SitePlanObject } | null>(null);
  const [paletteOpen, setPaletteOpen] = useState(false);
  const [assignUnitId, setAssignUnitId] = useState<number | null>(null);
  const [assignSearch, setAssignSearch] = useState('');
  const [collectionVillaId, setCollectionVillaId] = useState<number | null>(null);
  const [rowForm] = Form.useForm();
  const [assignForm] = Form.useForm();
  const [objectForm] = Form.useForm();
  const viewportRef = useRef<HTMLDivElement>(null);
  const [viewportWidth, setViewportWidth] = useState(1100);
  const [viewportHeight, setViewportHeight] = useState(760);

  // Parametrik yerleşim sihirbazı
  const [generateOpen, setGenerateOpen] = useState(false);
  const [genUnits, setGenUnits] = useState(7);
  const [genColumns, setGenColumns] = useState(4);
  const [genBlocks, setGenBlocks] = useState<BlockDraft[]>([]);
  const [genIncludeDefaults, setGenIncludeDefaults] = useState(true);
  const [genResetObjects, setGenResetObjects] = useState(false);

  const { data, isLoading, isFetching, refetch } = useQuery({ queryKey: ['site-map'], queryFn: () => siteMapApi.get() });

  const plan = data?.plan;
  const fitScale = plan ? Math.min(1, Math.max(0.35, (viewportWidth - 8) / plan.width)) : 1;
  const scale = fitScale * zoom;

  useEffect(() => {
    const element = viewportRef.current;
    if (!element) return;
    const observer = new ResizeObserver(() => {
      setViewportWidth(element.clientWidth);
      setViewportHeight(element.clientHeight);
    });
    observer.observe(element);
    setViewportWidth(element.clientWidth);
    setViewportHeight(element.clientHeight);
    return () => observer.disconnect();
  }, [isLoading]);

  const selected = useMemo(() => {
    if (!data || !selectedUnitId) return null;
    for (const row of data.rows) {
      const unit = row.units.find((u) => u.sitePlanUnitId === selectedUnitId);
      if (unit) return { unit, row };
    }
    return null;
  }, [data, selectedUnitId]);

  const assignUnit = useMemo(() => {
    if (!data || !assignUnitId) return null;
    for (const row of data.rows) {
      const unit = row.units.find((u) => u.sitePlanUnitId === assignUnitId);
      if (unit) return { unit, row };
    }
    return null;
  }, [data, assignUnitId]);

  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: ['site-map'] });
    queryClient.invalidateQueries({ queryKey: ['villas'] });
    queryClient.invalidateQueries({ queryKey: ['villa-blocks'] });
  };

  const moveRow = useMutation({
    mutationFn: ({ rowId, x, y }: { rowId: number; x: number; y: number }) => siteMapApi.moveRow(rowId, { x, y }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['site-map'] }),
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const saveRow = useMutation({
    mutationFn: (values: Record<string, unknown>) => rowEditor?.mode === 'edit' && rowEditor.row
      ? siteMapApi.updateRow(rowEditor.row.sitePlanRowId, values)
      : siteMapApi.createRow(values),
    onSuccess: () => {
      messageApi.success(rowEditor?.mode === 'edit' ? 'Sıra güncellendi.' : 'Yeni sıra eklendi.');
      setRowEditor(null);
      rowForm.resetFields();
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteRow = useMutation({
    mutationFn: (rowId: number) => siteMapApi.deleteRow(rowId),
    onSuccess: () => {
      messageApi.success('Sıra kaldırıldı. Villalar yerleşim dışına alındı.');
      setRowEditor(null);
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const assign = useMutation({
    mutationFn: ({ unitId, villaId, newVillaNo }: { unitId: number; villaId: number; newVillaNo?: string }) =>
      siteMapApi.assign(unitId, { villaId, newVillaNo }),
    onSuccess: () => {
      messageApi.success('Villa yuvaya yerleştirildi.');
      setAssignUnitId(null);
      assignForm.resetFields();
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const unassign = useMutation({
    mutationFn: (unitId: number) => siteMapApi.unassign(unitId),
    onSuccess: () => {
      messageApi.success('Villa yerleşimden kaldırıldı.');
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const planMode = useMutation({
    mutationFn: (mode: string) => siteMapApi.updatePlan({ backgroundMode: mode }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['site-map'] }),
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const generate = useMutation({
    mutationFn: () => siteMapApi.generateLayout({
      unitsPerBuilding: genUnits,
      columns: genColumns,
      blocks: genBlocks,
      resetObjects: genResetObjects,
      includeDefaults: genIncludeDefaults,
    }),
    onSuccess: (result) => {
      messageApi.success(`Yerleşim oluşturuldu: ${result.stats.rowCount} bina, ${result.stats.unitCount} yuva.`);
      setGenerateOpen(false);
      setSelectedUnitId(null);
      setEditMode(true);
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const saveObject = useMutation({
    mutationFn: (values: Record<string, unknown>) => {
      const payload = {
        name: String(values.name ?? ''),
        objectType: String(values.objectType ?? 'CommonArea'),
        width: Number(values.width ?? 150),
        height: Number(values.height ?? 90),
        rotation: Number(values.rotation ?? 0),
        color: values.color ? String(values.color) : null,
        notes: values.notes ? String(values.notes) : null,
      };
      return objectEditor?.mode === 'edit' && objectEditor.object
        ? siteMapApi.updateObject(objectEditor.object.sitePlanObjectId, payload)
        : siteMapApi.createObject(payload);
    },
    onSuccess: () => {
      messageApi.success(objectEditor?.mode === 'edit' ? 'Ortak alan güncellendi.' : 'Ortak alan eklendi.');
      setObjectEditor(null);
      objectForm.resetFields();
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const deleteObject = useMutation({
    mutationFn: (id: number) => siteMapApi.deleteObject(id),
    onSuccess: () => {
      messageApi.success('Ortak alan kaldırıldı.');
      setObjectEditor(null);
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const moveObject = useMutation({
    mutationFn: ({ id, x, y }: { id: number; x: number; y: number }) => siteMapApi.moveObject(id, { x, y }),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['site-map'] }),
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const resizeObject = useMutation({
    mutationFn: ({ id, width, height }: { id: number; width: number; height: number }) => {
      const current = data?.objects.find((o) => o.sitePlanObjectId === id);
      return siteMapApi.moveObject(id, { x: current?.x ?? 0, y: current?.y ?? 0, width, height });
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['site-map'] }),
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const rotateObject = useMutation({
    mutationFn: ({ id, rotation }: { id: number; rotation: number }) => {
      const current = data?.objects.find((o) => o.sitePlanObjectId === id);
      return siteMapApi.moveObject(id, { x: current?.x ?? 0, y: current?.y ?? 0, rotation });
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['site-map'] }),
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const swapRows = useMutation({
    mutationFn: ({ rowId, otherRowId }: { rowId: number; otherRowId: number }) => siteMapApi.swapRows(rowId, otherRowId),
    onSuccess: () => {
      messageApi.success('Binalar yer değiştirdi.');
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const planSetting = useMutation({
    mutationFn: (payload: Record<string, unknown>) => siteMapApi.updatePlan(payload),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['site-map'] }),
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const addFromPalette = useMutation({
    mutationFn: async ({ type, x, y }: { type: string; x?: number; y?: number }) => {
      if (type === 'Building') {
        return siteMapApi.createRow({
          name: `Yeni Bina ${(data?.rows.length ?? 0) + 1}`,
          unitCount: 7,
          rotation: 0,
          unitWidth: 40,
          unitDepth: 46,
          x: x == null ? undefined : Math.max(0, x - 140),
          y: y == null ? undefined : Math.max(0, y - 23),
        });
      }
      const preset = paletteByType(type);
      return siteMapApi.createObject({
        name: preset.label,
        objectType: type,
        width: preset.width,
        height: preset.height,
        rotation: 0,
        color: preset.color,
        x: x == null ? null : Math.max(0, x - preset.width / 2),
        y: y == null ? null : Math.max(0, y - preset.height / 2),
      });
    },
    onSuccess: () => {
      messageApi.success('Haritaya eklendi.');
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const duplicateObject = useMutation({
    mutationFn: (object: SitePlanObject) => siteMapApi.createObject({
      name: `${object.name} (kopya)`,
      objectType: object.objectType,
      width: object.width,
      height: object.height,
      rotation: object.rotation,
      color: object.color,
      notes: object.notes,
      x: object.x + 30,
      y: object.y + 30,
    }),
    onSuccess: () => {
      messageApi.success('Ortak alan kopyalandı.');
      setObjectEditor(null);
      invalidate();
    },
    onError: (error) => messageApi.error(getErrorMessage(error)),
  });

  const villaOptionsQuery = useQuery({
    queryKey: ['sitemap-villa-options', assignSearch],
    queryFn: () => villaApi.list({ page: 1, pageSize: 25, search: assignSearch || undefined, sortBy: 'villaNo' }),
    enabled: !!assignUnitId,
  });

  const openRowEditor = (mode: 'create' | 'edit', row?: SiteMapRow) => {
    setRowEditor({ mode, row });
    if (row) {
      rowForm.setFieldsValue({
        name: row.name,
        blockId: row.blockId ?? undefined,
        unitCount: row.units.length,
        rotation: row.rotation,
        unitWidth: row.unitWidth,
        unitDepth: row.unitDepth,
      });
    } else {
      rowForm.setFieldsValue({ unitCount: 7, rotation: 0, unitWidth: 40, unitDepth: 46, name: '' });
    }
  };

  const openAssign = (unit: SiteMapUnit) => {
    setAssignUnitId(unit.sitePlanUnitId);
    setAssignSearch('');
    assignForm.resetFields();
    if (unit.villaId) {
      assignForm.setFieldsValue({ villaId: unit.villaId, newVillaNo: unit.villaNo });
    }
  };

  const openGenerate = () => {
    const grouped = new Map<string, number>();
    (data?.rows ?? []).forEach((row) => {
      const key = row.blockName ?? row.name;
      grouped.set(key, (grouped.get(key) ?? 0) + 1);
    });
    let blocks: BlockDraft[] = [...grouped.entries()].map(([name, buildings]) => ({ name, buildings }));
    if (blocks.length === 0) blocks = [0, 1, 2].map((i) => ({ name: blockNameAt(i), buildings: 3 }));

    const counts = new Map<number, number>();
    (data?.rows ?? []).forEach((row) => counts.set(row.units.length, (counts.get(row.units.length) ?? 0) + 1));
    const commonUnits = [...counts.entries()].sort((a, b) => b[1] - a[1])[0]?.[0] ?? 7;

    setGenBlocks(blocks);
    setGenUnits(commonUnits);
    setGenColumns(4);
    setGenIncludeDefaults(true);
    setGenResetObjects(false);
    setGenerateOpen(true);
  };

  const openObjectEditor = (object?: SitePlanObject) => {
    if (object) {
      setObjectEditor({ mode: 'edit', object });
      objectForm.setFieldsValue({ ...object });
    } else {
      setObjectEditor({ mode: 'create' });
      objectForm.setFieldsValue({
        name: '', objectType: 'CommonArea', width: 150, height: 80, rotation: 0, color: '#0f766e', notes: '',
      });
    }
  };

  const scrollToUnit = (unitId: number) => {
    if (!data) return;
    const row = data.rows.find((r) => r.units.some((u) => u.sitePlanUnitId === unitId));
    const element = viewportRef.current;
    if (!row || !element) return;
    const unitIndex = row.units.findIndex((u) => u.sitePlanUnitId === unitId);
    element.scrollTo({
      left: Math.max(0, (row.x + unitIndex * row.unitWidth) * scale - element.clientWidth / 2),
      top: Math.max(0, row.y * scale - element.clientHeight / 2),
      behavior: 'smooth',
    });
  };

  const searchOptions = useMemo(() => {
    if (!data) return [];
    const placed = data.rows.flatMap((row) => row.units
      .filter((u) => u.villaId)
      .map((u) => ({
        value: u.sitePlanUnitId,
        label: `${u.label ?? u.villaNo} · ${row.blockName ?? row.name} · ${u.ownerNames ?? 'Malik yok'}`,
      })));
    const unplaced = data.unplacedVillas.map((v) => ({
      value: -v.villaId,
      label: `${v.villaNo} · ${v.blockName ?? ''} · ${v.ownerNames ?? 'Malik yok'} · yerleşimde değil`,
      disabled: true,
    }));
    return [...placed, ...unplaced];
  }, [data]);

  const stats = data?.stats;
  const totalBuildings = genBlocks.reduce((sum, block) => sum + (Number(block.buildings) || 0), 0);
  const unitsPer = Number(genUnits) || 0;
  const villaCount = stats?.totalVillas ?? 0;
  const blockVillaCount = (name: string) => data?.blocks.find((b) => b.name === name)?.villaCount ?? 0;
  let previewUnits = 0;
  let previewPlaced = 0;
  for (const block of genBlocks) {
    const buildings = Number(block.buildings) || 0;
    const blockVillas = blockVillaCount(block.name);
    previewPlaced += Math.min(blockVillas, buildings * unitsPer);
    let cursor = 0;
    for (let b = 0; b < buildings; b++) {
      const remaining = blockVillas - cursor;
      const count = remaining > 0 ? Math.min(unitsPer, remaining) : unitsPer;
      previewUnits += count;
      cursor += Math.min(count, Math.max(remaining, 0));
    }
  }
  const estimatedUnplaced = Math.max(0, villaCount - previewPlaced);
  const estimatedEmpty = Math.max(0, previewUnits - previewPlaced);

  return (
    <div>
      {contextHolder}
      <PageHeader
        icon={<EnvironmentOutlined />}
        title="Site Genel Görünüm"
        subtitle="Parametrik yerleşim planı · blok/bina/ev düzeni · ortak alanlar · tıkla-detay"
        extra={
          <Space wrap>
            <Select
              showSearch
              allowClear
              placeholder="Villa no veya malik ara..."
              style={{ width: 320 }}
              optionFilterProp="label"
              options={searchOptions}
              value={null}
              onChange={(value) => {
                if (typeof value !== 'number' || value < 0) return;
                setSelectedUnitId(value);
                scrollToUnit(value);
              }}
              suffixIcon={<AimOutlined />}
            />
            <Button icon={<ReloadOutlined />} loading={isFetching} onClick={() => refetch()}>Yenile</Button>
            {canEdit && (
              <>
                <Space size={6} style={{ padding: '0 6px' }}>
                  <EditOutlined style={{ color: editMode ? '#0f766e' : '#94a3b8' }} />
                  <Switch checked={editMode} onChange={setEditMode} size="small" />
                  <span style={{ fontSize: 12.5, color: editMode ? '#0f766e' : '#64748b', fontWeight: 600 }}>Düzenleme</span>
                </Space>
                <Button icon={<SettingOutlined />} onClick={openGenerate}>Yerleşim Kurulumu</Button>
                <Button icon={<AppstoreAddOutlined />} onClick={() => { setEditMode(true); setPaletteOpen(true); }}>Tesis Paleti</Button>
                <Button icon={<PlusOutlined />} onClick={() => openRowEditor('create')}>Yeni Sıra</Button>
              </>
            )}
          </Space>
        }
      />

      <div className="stat-grid" style={{ marginBottom: 16 }}>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Toplam Villa" value={stats?.totalVillas ?? 0} valueStyle={{ fontWeight: 700 }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>
            {number(stats?.rowCount)} bina · {number(stats?.unitCount)} yuva · {number(data?.objects.length)} ortak alan
          </div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Yerleşime Alınan" value={stats?.placedVillas ?? 0} valueStyle={{ fontWeight: 700, color: '#0f766e' }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>{number(stats?.emptyUnits)} boş yuva · {number(stats?.unplacedVillas)} yerleşim dışı</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Borçlu Villa" value={stats?.debtorVillas ?? 0} valueStyle={{ fontWeight: 700, color: '#b91c1c' }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>kırmızı: yüksek borç · sarı: az borç</div>
        </Card>
        <Card variant="borderless" className="kpi-card" styles={{ body: { padding: 16 } }}>
          <Statistic title="Toplam Alacak" value={stats?.totalBalance ?? 0} precision={2} prefix="₺"
            valueStyle={{ fontWeight: 700, color: '#b91c1c' }} />
          <div style={{ fontSize: 11.5, color: '#94a3b8' }}>yerleşimdeki villalar</div>
        </Card>
      </div>

      <Card variant="borderless" styles={{ body: { padding: 16 } }}>
        <div className="plan-toolbar">
          <Space size={[6, 6]} wrap>
            <span className="plan-legend"><i className="dot debt" /> Yüksek borç</span>
            <span className="plan-legend"><i className="dot low" /> Az borç</span>
            <span className="plan-legend"><i className="dot clear" /> Borçsuz</span>
            <span className="plan-legend"><i className="dot empty" /> Boş yuva</span>
            <span className="plan-legend"><i className="dot selected" /> Seçili</span>
            <Tag style={{ borderRadius: 999, marginLeft: 6 }}>{editMode ? 'Düzenleme modu' : 'Görüntüleme modu'}</Tag>
          </Space>
          <Space wrap>
            <Tooltip title="Izgara görünümü">
              <Space size={4} style={{ padding: '0 4px' }}>
                <Switch size="small" checked={plan?.showGrid ?? true} disabled={!canEdit}
                  onChange={(checked) => planSetting.mutate({ showGrid: checked })} />
                <span style={{ fontSize: 12, color: '#64748b' }}>Izgara</span>
              </Space>
            </Tooltip>
            <Tooltip title="Sürüklerken ızgaraya hizala">
              <Space size={4} style={{ padding: '0 4px' }}>
                <Switch size="small" checked={plan?.snapToGrid ?? true} disabled={!canEdit}
                  onChange={(checked) => planSetting.mutate({ snapToGrid: checked })} />
                <span style={{ fontSize: 12, color: '#64748b' }}>Hizala</span>
              </Space>
            </Tooltip>
            <Select
              size="small"
              value={plan?.backgroundMode ?? 'Schematic'}
              onChange={(value) => canEdit ? planMode.mutate(value) : undefined}
              disabled={!canEdit}
              options={[
                { value: 'Schematic', label: 'Şematik plan' },
                { value: 'Satellite', label: 'Uydu görünümü' },
              ]}
              style={{ width: 150 }}
            />
            <Button size="small" icon={<ZoomOutOutlined />} onClick={() => setZoom((z) => Math.max(0.6, Math.round((z - 0.15) * 100) / 100))} />
            <span style={{ fontSize: 12, color: '#64748b', minWidth: 42, textAlign: 'center' }}>{Math.round(zoom * 100)}%</span>
            <Button size="small" icon={<ZoomInOutlined />} onClick={() => setZoom((z) => Math.min(2.2, Math.round((z + 0.15) * 100) / 100))} />
            <Tooltip title="Genişliğe sığdır">
              <Button size="small" icon={<CompressOutlined />} onClick={() => {
                setZoom(1);
                viewportRef.current?.scrollTo({ left: 0, top: 0, behavior: 'smooth' });
              }} />
            </Tooltip>
            <Tooltip title="Tüm planı sığdır">
              <Button size="small" icon={<FullscreenOutlined />} onClick={() => {
                if (!plan) return;
                const fitWidth = (viewportWidth - 8) / plan.width;
                const fitHeight = (viewportHeight - 8) / plan.height;
                const target = Math.min(fitWidth, fitHeight) / Math.max(0.01, fitScale);
                setZoom(Math.max(0.4, Math.min(1.5, Math.round(target * 100) / 100)));
                viewportRef.current?.scrollTo({ left: 0, top: 0, behavior: 'smooth' });
              }} />
            </Tooltip>
          </Space>
        </div>

        {editMode && canEdit && (
          <Alert
            type="info"
            showIcon
            style={{ margin: '4px 0 12px' }}
            message="Düzenleme ipuçları"
            description="Sıraları tutamaçtan, havuz/market gibi ortak alanları üzerinden sürükleyin; sağ alt köşeden boyutlandırın, üst köşeden döndürün. Bir binayı diğerinin üzerine bırakırsanız yer değiştirir. Boş eve tıklayarak villa atayın; dolu evde numarayı değiştirin."
          />
        )}

        <div ref={viewportRef} className="plan-viewport">
          {isLoading || !data || !plan ? (
            <div style={{ padding: 80, textAlign: 'center', color: '#94a3b8' }}>Yerleşim planı yükleniyor...</div>
          ) : data.rows.length === 0 ? (
            <div style={{ padding: 60, textAlign: 'center' }}>
              <p>Henüz yerleşim oluşturulmamış.</p>
              {canEdit && (
                <Button type="primary" icon={<SettingOutlined />} onClick={openGenerate}>
                  Yerleşim Kurulumunu Başlat
                </Button>
              )}
            </div>
          ) : (
            <div style={{ width: plan.width * scale, height: plan.height * scale, position: 'relative', margin: '0 auto' }}>
              <div style={{
                width: plan.width, height: plan.height, position: 'absolute', top: 0, left: 0,
                transform: `scale(${scale})`, transformOrigin: 'top left',
              }}>
                <PlanCanvas
                  data={data}
                  scale={scale}
                  editMode={editMode && canEdit}
                  selectedUnitId={selectedUnitId}
                  matchIds={new Set()}
                  onSelectUnit={(unit) => {
                    setSelectedUnitId(unit.sitePlanUnitId);
                    if (editMode && canEdit && !unit.villaId) openAssign(unit);
                  }}
                  onMoveRow={(rowId, x, y) => moveRow.mutate({ rowId, x, y })}
                  onRowSettings={(row) => openRowEditor('edit', row)}
                  onSwapRows={(rowId, otherRowId) => swapRows.mutate({ rowId, otherRowId })}
                  onSelectObject={(object) => openObjectEditor(object)}
                  onMoveObject={(id, x, y) => moveObject.mutate({ id, x, y })}
                  onResizeObject={(id, width, height) => resizeObject.mutate({ id, width, height })}
                  onRotateObject={(id, rotation) => rotateObject.mutate({ id, rotation })}
                  onDropPalette={(type, x, y) => addFromPalette.mutate({ type, x, y })}
                />
              </div>
            </div>
          )}
        </div>

        {data && data.unplacedVillas.length > 0 && (
          <div style={{ marginTop: 12, display: 'flex', gap: 8, alignItems: 'center', flexWrap: 'wrap' }}>
            <Tag color="orange" style={{ borderRadius: 999 }}>{data.unplacedVillas.length} villa yerleşimde değil</Tag>
            {canEdit && (
              <Button size="small" type="link" onClick={() => {
                openRowEditor('create');
                messageApi.info('Yeni sıra oluşturup boş yuvalara tıklayarak villaları yerleştirebilirsiniz.');
              }}>
                Yeni sıra ekle
              </Button>
            )}
            <span style={{ fontSize: 12, color: '#94a3b8' }}>
              {data.unplacedVillas.slice(0, 8).map((v) => v.villaNo).join(', ')}
              {data.unplacedVillas.length > 8 ? '…' : ''}
            </span>
          </div>
        )}
      </Card>

      {/* ---------- Tesis paleti ---------- */}
      <Drawer
        open={paletteOpen}
        onClose={() => setPaletteOpen(false)}
        title="Tesis Paleti"
        width={540}
        destroyOnHidden
      >
        <Alert
          type="info"
          showIcon
          style={{ marginBottom: 16 }}
          message="Sürükle-bırak ile tasarla"
          description="Bir tesisi veya binayı haritaya sürükleyip bırakın; dilerseniz karta tıklayarak otomatik yerleştirin. Yerleştirdikten sonra taşıyabilir, döndürebilir ve boyutlandırabilirsiniz."
        />

        <div className="tiny-label" style={{ marginBottom: 8 }}>Binalar</div>
        <div className="palette-grid">
          <div
            className="palette-item"
            draggable
            onDragStart={(event) => {
              event.dataTransfer.setData('application/x-villasite360', 'Building');
              event.dataTransfer.effectAllowed = 'copy';
            }}
            onClick={() => addFromPalette.mutate({ type: 'Building' })}
          >
            <span className="palette-emoji">🏘️</span>
            <span>Bina (7 ev)</span>
          </div>
        </div>

        {paletteGroups.map((group) => (
          <div key={group} style={{ marginTop: 16 }}>
            <div className="tiny-label" style={{ marginBottom: 8 }}>{group}</div>
            <div className="palette-grid">
              {PALETTE.filter((item) => item.group === group).map((item) => (
                <div
                  key={item.type}
                  className="palette-item"
                  draggable
                  onDragStart={(event) => {
                    event.dataTransfer.setData('application/x-villasite360', item.type);
                    event.dataTransfer.effectAllowed = 'copy';
                  }}
                  onClick={() => addFromPalette.mutate({ type: item.type })}
                >
                  <span className="palette-emoji" style={{ background: `${item.color}22` }}>{item.emoji}</span>
                  <span>{item.label}</span>
                </div>
              ))}
            </div>
          </div>
        ))}

        <Button
          block
          style={{ marginTop: 18 }}
          icon={<PlusOutlined />}
          onClick={() => { setPaletteOpen(false); openObjectEditor(); }}
        >
          Listede olmayan özel alan ekle
        </Button>
      </Drawer>

      <Drawer
        open={!!selected}
        onClose={() => setSelectedUnitId(null)}
        title={selected?.unit.villaId ? `Villa ${selected.unit.villaNo}` : 'Boş Yuva'}
        width={400}
        destroyOnHidden
        extra={selected?.unit.villaId ? (
          <Tag color={selected.unit.balance > 3000 ? 'red' : selected.unit.balance > 0.5 ? 'gold' : 'green'} style={{ borderRadius: 999 }}>
            {selected.unit.balance > 0.5 ? money(selected.unit.balance) : 'Borç yok'}
          </Tag>
        ) : null}
      >
        {selected && (
          <div>
            {selected.unit.villaId ? (
              <>
                <div style={{ display: 'flex', gap: 12, alignItems: 'center', marginBottom: 16 }}>
                  <div style={{
                    width: 54, height: 54, borderRadius: 16, display: 'grid', placeItems: 'center',
                    background: selected.unit.balance > 0.5 ? '#fee2e2' : '#dcfce7',
                    color: selected.unit.balance > 0.5 ? '#991b1b' : '#166534', fontWeight: 800,
                  }}>
                    {selected.unit.villaNo}
                  </div>
                  <div>
                    <div style={{ fontWeight: 700, fontSize: 16 }}>{selected.row.name}</div>
                    <div style={{ fontSize: 12, color: '#94a3b8' }}>
                      {selected.unit.blockName} · {selected.unit.isOccupied ? 'Dolu' : 'Boş'} · {villaStatusLabels[selected.unit.villaStatus ?? 'Active']}
                    </div>
                  </div>
                </div>

                <div className="site-unit-facts">
                  <div>
                    <span className="tiny-label">Malik</span>
                    <div>{selected.unit.ownerNames ?? 'Atanmamış'}</div>
                    {selected.unit.ownerPhone && <div style={{ fontSize: 12, color: '#94a3b8' }}>{selected.unit.ownerPhone}</div>}
                  </div>
                  <div>
                    <span className="tiny-label">Kiracı</span>
                    <div>{selected.unit.tenantName ?? 'Yok'}</div>
                  </div>
                  <div>
                    <span className="tiny-label">Açık Borç</span>
                    <div>{selected.unit.openDueCount} kayıt</div>
                  </div>
                  <div>
                    <span className="tiny-label">Cari Bakiye</span>
                    <div style={{ color: selected.unit.balance > 0.5 ? '#b91c1c' : '#15803d', fontWeight: 700 }}>
                      {money(selected.unit.balance)}
                    </div>
                  </div>
                </div>

                <Space direction="vertical" style={{ width: '100%', marginTop: 18 }}>
                  <Button block type="primary" icon={<ApartmentOutlined />} onClick={() => navigate(`/villas/${selected.unit.villaId}`)}>
                    Villa Kartını Aç
                  </Button>
                  {hasPermission('collections.write') && (
                    <Button block icon={<WalletOutlined />} onClick={() => setCollectionVillaId(selected.unit.villaId!)}>
                      Tahsilat Al
                    </Button>
                  )}
                  <Button block icon={<UserOutlined />} onClick={() => navigate(`/villas/${selected.unit.villaId}`)}>
                    Malik / Kiracı Bilgileri
                  </Button>
                  {editMode && canEdit && (
                    <>
                      <Button block icon={<SettingOutlined />} onClick={() => openAssign(selected.unit)}>
                        Numarayı Değiştir / Villa Ata
                      </Button>
                      <Button
                        block
                        danger
                        onClick={() => Modal.confirm({
                          title: 'Villa yerleşimden kaldırılsın mı?',
                          content: 'Villa kaydı ve cari hesabı silinmez; yalnızca plan üzerindeki eşleşme kaldırılır.',
                          okText: 'Kaldır', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                          onOk: () => unassign.mutate(selected.unit.sitePlanUnitId),
                        })}
                      >
                        Yerleşimden Kaldır
                      </Button>
                    </>
                  )}
                </Space>
              </>
            ) : (
              <div>
                <Alert type="info" showIcon message="Bu yuva henüz bir villaya atanmamış." style={{ marginBottom: 16 }} />
                {canEdit ? (
                  <Button block type="primary" icon={<PlusOutlined />} onClick={() => openAssign(selected.unit)}>
                    Villa Ata
                  </Button>
                ) : (
                  <div style={{ fontSize: 13, color: '#94a3b8' }}>Atama yapmak için düzenleme yetkisi gerekir.</div>
                )}
                <div style={{ marginTop: 16, fontSize: 12.5, color: '#64748b' }}>
                  Sıra: <b>{selected.row.name}</b> · Yuva sırası: <b>{selected.unit.sequence}</b>
                </div>
              </div>
            )}
          </div>
        )}
      </Drawer>

      {/* ---------- Sıra ayarları ---------- */}
      <Modal
        open={!!rowEditor}
        title={rowEditor?.mode === 'edit' ? `Sıra Ayarları · ${rowEditor.row?.name}` : 'Yeni Sıra'}
        onCancel={() => setRowEditor(null)}
        onOk={() => rowForm.submit()}
        okText="Kaydet"
        cancelText="Vazgeç"
        confirmLoading={saveRow.isPending}
        destroyOnHidden
        width={560}
        footer={(_, { OkBtn, CancelBtn }) => (
          <div style={{ display: 'flex', justifyContent: 'space-between', width: '100%' }}>
            <div>
              {rowEditor?.mode === 'edit' && (
                <Button danger icon={<DeleteOutlined />} onClick={() => Modal.confirm({
                  title: 'Sıra silinsin mi?',
                  content: 'Sıradaki villaların yerleşim eşleşmeleri kaldırılır. Villa kayıtları korunur.',
                  okText: 'Sil', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                  onOk: () => rowEditor.row && deleteRow.mutate(rowEditor.row.sitePlanRowId),
                })}>
                  Sırayı Sil
                </Button>
              )}
            </div>
            <Space>
              <CancelBtn />
              <OkBtn />
            </Space>
          </div>
        )}
      >
        <Form
          form={rowForm}
          layout="vertical"
          style={{ marginTop: 12 }}
          onFinish={(values) => saveRow.mutate({
            name: values.name,
            blockId: values.blockId ?? null,
            unitCount: values.unitCount,
            rotation: values.rotation ?? 0,
            unitWidth: values.unitWidth ?? 40,
            unitDepth: values.unitDepth ?? 46,
          })}
        >
          <Row gutter={12}>
            <Col span={14}>
              <Form.Item name="name" label="Sıra Adı" rules={[{ required: true, message: 'Sıra adı zorunludur.' }]}>
                <Input placeholder="Örn. A Blok · 1. Bina" />
              </Form.Item>
            </Col>
            <Col span={10}>
              <Form.Item name="blockId" label="Blok">
                <Select allowClear placeholder="Blok seçin" options={(data?.blocks ?? []).map((b) => ({ value: b.blockId, label: b.name }))} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={8}>
              <Form.Item name="unitCount" label="Yuva Sayısı" rules={[{ required: true }]}>
                <InputNumber min={1} max={30} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="rotation" label="Dönüş (°)">
                <InputNumber min={-180} max={180} step={15} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={8}>
              <Form.Item name="unitWidth" label="Ev Genişliği">
                <InputNumber min={20} max={80} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={8}>
              <Form.Item name="unitDepth" label="Ev Derinliği">
                <InputNumber min={20} max={90} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={16}>
              <div style={{ fontSize: 12.5, color: '#64748b', marginTop: 30 }}>
                Yuva sayısını artırınca boş evler eklenir. Eşleşmiş ev varken sayı azaltılamaz.
              </div>
            </Col>
          </Row>
        </Form>
      </Modal>

      {/* ---------- Villa eşleştirme ---------- */}
      <Modal
        open={!!assignUnitId}
        title={assignUnit?.unit.villaId ? `Yuva Eşleştirmesi · ${assignUnit.row.name}` : `Villa Ata · ${assignUnit?.row.name ?? ''}`}
        onCancel={() => setAssignUnitId(null)}
        onOk={() => assignForm.submit()}
        okText="Kaydet"
        cancelText="Vazgeç"
        confirmLoading={assign.isPending}
        destroyOnHidden
        width={520}
      >
        <Form
          form={assignForm}
          layout="vertical"
          style={{ marginTop: 12 }}
          onFinish={(values) => {
            if (!assignUnitId) return;
            assign.mutate({ unitId: assignUnitId, villaId: values.villaId, newVillaNo: values.newVillaNo || undefined });
          }}
        >
          <Form.Item name="villaId" label="Villa" rules={[{ required: true, message: 'Villa seçin.' }]}>
            <Select
              showSearch
              filterOption={false}
              placeholder="Villa no veya malik ara..."
              onSearch={setAssignSearch}
              loading={villaOptionsQuery.isFetching}
              onChange={(value) => {
                const villa = villaOptionsQuery.data?.items.find((v) => v.villaId === value);
                if (villa) assignForm.setFieldsValue({ newVillaNo: villa.villaNo });
              }}
              options={(villaOptionsQuery.data?.items ?? []).map((v) => ({
                value: v.villaId,
                label: `${v.villaNo} · ${v.ownerNames ?? 'Malik yok'} · ${v.blockName ?? ''}`,
              }))}
            />
          </Form.Item>
          <Form.Item
            name="newVillaNo"
            label="Planda görünecek numara"
            extra="Numarayı değiştirirseniz villa numarası ve ana cari hesap kodu güncellenir."
            rules={[{ required: true, message: 'Numara girin.' }]}
          >
            <Input placeholder="Örn. A001" />
          </Form.Item>
          <div style={{ fontSize: 12, color: '#64748b' }}>
            Seçilen villa başka bir sırada eşleşmişse otomatik olarak bu yuvaya taşınır.
          </div>
        </Form>
      </Modal>

      {/* ---------- Parametrik yerleşim kurulumu ---------- */}
      <Modal
        open={generateOpen}
        title="Yerleşim Kurulumu"
        onCancel={() => setGenerateOpen(false)}
        onOk={() => {
          if (genBlocks.length === 0) {
            messageApi.error('En az bir blok tanımlayın.');
            return;
          }
          if (genBlocks.some((b) => !b.buildings || b.buildings < 1)) {
            messageApi.error('Her blok için bina sayısı en az 1 olmalıdır.');
            return;
          }
          generate.mutate();
        }}
        okText="Yerleşimi Oluştur"
        cancelText="Vazgeç"
        confirmLoading={generate.isPending}
        destroyOnHidden
        width={760}
      >
        <Alert
          type="warning"
          showIcon
          style={{ marginBottom: 16 }}
          message="Mevcut sıralar yeniden oluşturulacak"
          description="Villa kayıtları silinmez; yalnızca plan üzerindeki sıralar ve eşleşmeler yenilenir. Villa numaraları korunur."
        />

        <Row gutter={16}>
          <Col span={8}>
            <div className="tiny-label">Blok sayısı</div>
            <InputNumber
              min={1}
              max={26}
              value={genBlocks.length}
              onChange={(value) => {
                const count = Math.max(1, Math.min(26, Number(value) || 1));
                setGenBlocks((prev) => {
                  const next = [...prev];
                  while (next.length < count) next.push({ name: blockNameAt(next.length), buildings: 1 });
                  return next.slice(0, count);
                });
              }}
              style={{ width: '100%', marginTop: 4 }}
            />
          </Col>
          <Col span={8}>
            <div className="tiny-label">Bina başına ev</div>
            <InputNumber min={1} max={20} value={genUnits} onChange={(value) => setGenUnits(Number(value) || 1)}
              style={{ width: '100%', marginTop: 4 }} />
          </Col>
          <Col span={8}>
            <div className="tiny-label">Yerleşim kolonu</div>
            <InputNumber min={1} max={8} value={genColumns} onChange={(value) => setGenColumns(Number(value) || 1)}
              style={{ width: '100%', marginTop: 4 }} />
          </Col>
        </Row>

        <Divider style={{ margin: '14px 0' }} />

        <div className="tiny-label" style={{ marginBottom: 8 }}>Bloklar ve bina sayıları</div>
        <div style={{ display: 'grid', gap: 8, maxHeight: 230, overflow: 'auto', paddingRight: 4 }}>
          {genBlocks.map((block, index) => (
            <Row gutter={8} key={index} align="middle">
              <Col span={3}>
                <Tag color="teal" style={{ borderRadius: 999 }}>{index + 1}</Tag>
              </Col>
              <Col span={13}>
                <Input
                  value={block.name}
                  placeholder={blockNameAt(index)}
                  onChange={(event) => setGenBlocks((prev) => prev.map((b, i) => i === index ? { ...b, name: event.target.value } : b))}
                />
              </Col>
              <Col span={8}>
                <InputNumber
                  min={1}
                  max={30}
                  value={block.buildings}
                  addonAfter="bina"
                  style={{ width: '100%' }}
                  onChange={(value) => setGenBlocks((prev) => prev.map((b, i) => i === index ? { ...b, buildings: Number(value) || 1 } : b))}
                />
              </Col>
            </Row>
          ))}
        </div>

        <Divider style={{ margin: '14px 0' }} />

        <Row gutter={16}>
          <Col xs={24} md={12}>
            <Space direction="vertical" size={10} style={{ width: '100%' }}>
              <Space>
                <Switch checked={genIncludeDefaults} onChange={setGenIncludeDefaults} size="small" />
                <span style={{ fontSize: 13 }}>Varsayılan ortak alanları ekle (havuz, market, sosyal tesis...)</span>
              </Space>
              <Space>
                <Switch checked={genResetObjects} onChange={setGenResetObjects} size="small" />
                <span style={{ fontSize: 13 }}>Mevcut ortak alanları temizle</span>
              </Space>
            </Space>
          </Col>
          <Col xs={24} md={12}>
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(2, 1fr)', gap: 8 }}>
              <div className="gen-preview"><span>Bina</span><b>{number(totalBuildings)}</b></div>
              <div className="gen-preview"><span>Yuva</span><b>{number(previewUnits)}</b></div>
              <div className="gen-preview"><span>Yerleşecek villa</span><b style={{ color: '#0f766e' }}>{number(previewPlaced)}</b></div>
              <div className="gen-preview"><span>Boş yuva</span><b>{number(estimatedEmpty)}</b></div>
            </div>
          </Col>
        </Row>

        {estimatedUnplaced > 0 && (
          <Alert
            type="warning"
            showIcon
            style={{ marginTop: 12 }}
            message={`${estimatedUnplaced} villa bu parametrelerde yerleşim dışında kalacak`}
            description="Daha fazla bina ekleyin veya bina başına ev sayısını artırın. Yerleşim dışı villaları daha sonra tek tek de atayabilirsiniz."
          />
        )}
        {estimatedEmpty > 0 && estimatedUnplaced === 0 && (
          <Alert
            type="info"
            showIcon
            style={{ marginTop: 12 }}
            message={`${estimatedEmpty} yuva boş kalacak`}
            description="Boş yuvalara daha sonra haritadan villa atayabilirsiniz."
          />
        )}
      </Modal>

      {/* ---------- Ortak alan düzenleme ---------- */}
      <Modal
        open={!!objectEditor}
        title={objectEditor?.mode === 'edit' ? `Ortak Alan · ${objectEditor.object?.name}` : 'Yeni Ortak Alan'}
        onCancel={() => setObjectEditor(null)}
        onOk={() => objectForm.submit()}
        okText="Kaydet"
        cancelText="Vazgeç"
        confirmLoading={saveObject.isPending}
        destroyOnHidden
        width={560}
        footer={(_, { OkBtn, CancelBtn }) => (
          <div style={{ display: 'flex', justifyContent: 'space-between', width: '100%' }}>
            <div>
              {objectEditor?.mode === 'edit' && (
                <Space>
                  <Button icon={<CopyOutlined />} onClick={() => objectEditor.object && duplicateObject.mutate(objectEditor.object)}>
                    Kopyala
                  </Button>
                  <Button danger icon={<DeleteOutlined />} onClick={() => Modal.confirm({
                    title: 'Ortak alan kaldırılsın mı?',
                    okText: 'Kaldır', cancelText: 'Vazgeç', okButtonProps: { danger: true },
                    onOk: () => objectEditor.object && deleteObject.mutate(objectEditor.object.sitePlanObjectId),
                  })}>
                    Kaldır
                  </Button>
                </Space>
              )}
            </div>
            <Space>
              <CancelBtn />
              <OkBtn />
            </Space>
          </div>
        )}
      >
        <Form
          form={objectForm}
          layout="vertical"
          style={{ marginTop: 12 }}
          onFinish={(values) => saveObject.mutate(values)}
        >
          <Row gutter={12}>
            <Col span={14}>
              <Form.Item name="name" label="Ad" rules={[{ required: true, message: 'Ad zorunludur.' }]}>
                <Input placeholder="Örn. Havuz" />
              </Form.Item>
            </Col>
            <Col span={10}>
              <Form.Item name="objectType" label="Tür" rules={[{ required: true }]}>
                <Select
                  options={AMENITIES.map((a) => ({ value: a.type, label: `${a.emoji} ${a.label}` }))}
                  onChange={(type) => {
                    const amenity = amenityByType(type);
                    objectForm.setFieldsValue({
                      name: amenity.label,
                      width: amenity.width,
                      height: amenity.height,
                      color: amenity.color,
                    });
                  }}
                />
              </Form.Item>
            </Col>
          </Row>
          <Row gutter={12}>
            <Col span={7}>
              <Form.Item name="width" label="Genişlik">
                <InputNumber min={50} max={600} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={7}>
              <Form.Item name="height" label="Yükseklik">
                <InputNumber min={36} max={400} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={5}>
              <Form.Item name="rotation" label="Dönüş (°)">
                <InputNumber min={-180} max={180} step={15} style={{ width: '100%' }} />
              </Form.Item>
            </Col>
            <Col span={5}>
              <Form.Item name="color" label="Renk">
                <Input type="color" style={{ width: '100%', height: 38, padding: 3 }} />
              </Form.Item>
            </Col>
          </Row>
          <Form.Item name="notes" label="Not">
            <Input.TextArea rows={2} placeholder="Örn. Yönetim binası yanında, 08:00-22:00" />
          </Form.Item>
          <Alert
            type="info"
            showIcon
            message="İpucu"
            description="Ortak alanı plan üzerinde sürükleyerek konumlandırabilir, sağ alt köşesinden boyutlandırabilirsiniz."
          />
        </Form>
      </Modal>

      <NewCollectionModal
        open={!!collectionVillaId}
        onClose={() => setCollectionVillaId(null)}
        villaId={collectionVillaId ?? undefined}
        onCreated={() => invalidate()}
      />
    </div>
  );
}
