"use client";

import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Pin, PinOff, Plus, Trash2, Edit2, X } from "lucide-react";
import { customersApi, type CustomerNote } from "@/lib/api/customers";
import { queryKeys } from "@/lib/query/keys";
import { formatDate } from "@/lib/utils";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { ContentCard, ConfirmDialog, EmptyState, toast } from "@/components/shared";

type CustomerNotesPanelProps = {
  customerId: number;
  initialNotes?: CustomerNote[];
};

export function CustomerNotesPanel({ customerId, initialNotes }: CustomerNotesPanelProps) {
  const queryClient = useQueryClient();
  const [content, setContent] = useState("");
  const [isPinned, setIsPinned] = useState(false);
  const [editingNote, setEditingNote] = useState<CustomerNote | null>(null);
  const [deletingNoteId, setDeletingNoteId] = useState<number | null>(null);

  const { data } = useQuery({
    queryKey: queryKeys.customers.notes(customerId, 1),
    queryFn: () => customersApi.notes(customerId),
    initialData: initialNotes
      ? {
          items: initialNotes,
          page: 1,
          pageSize: 20,
          totalItems: initialNotes.length,
          totalPages: 1,
          hasNext: false,
          hasPrevious: false,
        }
      : undefined,
  });

  const invalidate = () => {
    queryClient.invalidateQueries({ queryKey: queryKeys.customers.profile(customerId) });
    queryClient.invalidateQueries({ queryKey: queryKeys.customers.notes(customerId, 1) });
    queryClient.invalidateQueries({ queryKey: queryKeys.customers.activity(customerId, 1) });
  };

  const resetForm = () => {
    setContent("");
    setIsPinned(false);
    setEditingNote(null);
  };

  const addMutation = useMutation({
    mutationFn: () => customersApi.addNote(customerId, content, isPinned),
    onSuccess: () => {
      toast.success("تمت إضافة الملاحظة");
      resetForm();
      invalidate();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const updateMutation = useMutation({
    mutationFn: () =>
      editingNote
        ? customersApi.updateNote(customerId, editingNote.id, content, isPinned)
        : Promise.reject(),
    onSuccess: () => {
      toast.success("تم تحديث الملاحظة");
      resetForm();
      invalidate();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const deleteMutation = useMutation({
    mutationFn: (noteId: number) => customersApi.deleteNote(customerId, noteId),
    onSuccess: () => {
      toast.success("تم حذف الملاحظة");
      setDeletingNoteId(null);
      invalidate();
    },
    onError: (e: Error) => toast.error(e.message),
  });

  const startEdit = (note: CustomerNote) => {
    setEditingNote(note);
    setContent(note.content);
    setIsPinned(note.isPinned);
  };

  const notes = data?.items ?? [];
  const isEditing = editingNote !== null;

  return (
    <ContentCard title="الملاحظات" description={`${data?.totalItems ?? notes.length} ملاحظة`}>
      <div className="space-y-4">
        {isEditing ? (
          <div className="rounded-lg border border-primary/30 bg-primary/5 p-4 space-y-3">
            <div className="flex items-center justify-between gap-2">
              <p className="text-sm font-medium">تعديل ملاحظة</p>
              <Button type="button" variant="ghost" size="sm" onClick={resetForm}>
                <X className="size-4" />
                إلغاء
              </Button>
            </div>
            <Textarea
              rows={3}
              value={content}
              onChange={(e) => setContent(e.target.value)}
            />
            <div className="flex flex-wrap items-center justify-between gap-2">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => setIsPinned((p) => !p)}
                className={isPinned ? "text-primary" : ""}
              >
                {isPinned ? <Pin className="size-4" /> : <PinOff className="size-4" />}
                {isPinned ? "مثبّتة" : "تثبيت"}
              </Button>
              <Button
                size="sm"
                disabled={!content.trim() || updateMutation.isPending}
                onClick={() => updateMutation.mutate()}
              >
                حفظ التعديل
              </Button>
            </div>
          </div>
        ) : (
          <div className="space-y-2">
            <Textarea
              placeholder="أضف ملاحظة جديدة..."
              rows={3}
              value={content}
              onChange={(e) => setContent(e.target.value)}
            />
            <div className="flex flex-wrap items-center justify-between gap-2">
              <Button
                type="button"
                variant="ghost"
                size="sm"
                onClick={() => setIsPinned((p) => !p)}
                className={isPinned ? "text-primary" : ""}
              >
                {isPinned ? <Pin className="size-4" /> : <PinOff className="size-4" />}
                {isPinned ? "مثبّتة" : "تثبيت"}
              </Button>
              <Button
                size="sm"
                disabled={!content.trim() || addMutation.isPending}
                onClick={() => addMutation.mutate()}
              >
                <Plus className="size-4" />
                إضافة ملاحظة
              </Button>
            </div>
          </div>
        )}

        {notes.length === 0 ? (
          <EmptyState title="لا توجد ملاحظات" description="أضف أول ملاحظة لهذا العميل" />
        ) : (
          <ul className="space-y-3">
            {notes.map((note) => (
              <li
                key={note.id}
                className={`rounded-lg border p-4 space-y-2 ${
                  editingNote?.id === note.id ? "ring-2 ring-primary/40" : ""
                }`}
              >
                <div className="flex items-start justify-between gap-2">
                  <div className="flex items-center gap-2 text-xs text-muted-foreground">
                    {note.isPinned && <Pin className="size-3 text-primary" />}
                    <span>{formatDate(note.createdAt)}</span>
                  </div>
                  <div className="flex gap-1">
                    <Button
                      size="icon"
                      variant="ghost"
                      className="size-8"
                      aria-label="تعديل الملاحظة"
                      disabled={isEditing && editingNote?.id !== note.id}
                      onClick={() => startEdit(note)}
                    >
                      <Edit2 className="size-3.5" />
                    </Button>
                    <Button
                      size="icon"
                      variant="ghost"
                      className="size-8 text-destructive"
                      aria-label="حذف الملاحظة"
                      onClick={() => setDeletingNoteId(note.id)}
                    >
                      <Trash2 className="size-3.5" />
                    </Button>
                  </div>
                </div>
                <p className="text-sm whitespace-pre-wrap">{note.content}</p>
              </li>
            ))}
          </ul>
        )}
      </div>

      <ConfirmDialog
        open={deletingNoteId !== null}
        onOpenChange={(o) => !o && setDeletingNoteId(null)}
        title="حذف الملاحظة"
        description="هل أنت متأكد من حذف هذه الملاحظة؟"
        confirmText="حذف"
        destructive
        loading={deleteMutation.isPending}
        onConfirm={() => deletingNoteId && deleteMutation.mutate(deletingNoteId)}
      />
    </ContentCard>
  );
}
