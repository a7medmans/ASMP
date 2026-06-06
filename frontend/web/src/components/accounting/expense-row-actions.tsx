"use client";



import { Ban, MoreVertical, Pencil, Send, Trash2 } from "lucide-react";

import { Button } from "@/components/ui/button";

import {

  DropdownMenu,

  DropdownMenuContent,

  DropdownMenuItem,

  DropdownMenuSeparator,

  DropdownMenuTrigger,

} from "@/components/ui/dropdown-menu";

import type { ExpenseListItem } from "@/lib/api/accounting";



const DRAFT = 1;

const POSTED = 2;



type Props = {

  expense: ExpenseListItem;

  canWrite: boolean;

  postingId?: number | null;

  voidingId?: number | null;

  onPost: (id: number) => void;

  onEdit: (id: number) => void;

  onDelete: (expense: ExpenseListItem) => void;

  onVoid: (expense: ExpenseListItem) => void;

};



export function ExpenseRowActions({

  expense,

  canWrite,

  postingId,

  voidingId,

  onPost,

  onEdit,

  onDelete,

  onVoid,

}: Props) {

  if (!canWrite || (expense.status !== DRAFT && expense.status !== POSTED)) {

    return <span className="text-xs text-muted-foreground">—</span>;

  }



  const busy = postingId === expense.id || voidingId === expense.id;



  return (

    <DropdownMenu>

      <DropdownMenuTrigger asChild>

        <Button

          type="button"

          variant="ghost"

          size="icon"

          className="h-8 w-8"

          aria-label="إجراءات المصروف"

          disabled={busy}

          onClick={(e) => e.stopPropagation()}

        >

          <MoreVertical className="h-4 w-4" />

        </Button>

      </DropdownMenuTrigger>

      <DropdownMenuContent align="start" className="w-48">

        {expense.status === DRAFT && (

          <>

            <DropdownMenuItem

              onClick={(e) => {

                e.stopPropagation();

                onPost(expense.id);

              }}

            >

              <Send className="h-4 w-4 ml-2" />

              ترحيل

            </DropdownMenuItem>

            <DropdownMenuItem

              onClick={(e) => {

                e.stopPropagation();

                onEdit(expense.id);

              }}

            >

              <Pencil className="h-4 w-4 ml-2" />

              تعديل

            </DropdownMenuItem>

            <DropdownMenuSeparator />

            <DropdownMenuItem

              className="text-destructive focus:text-destructive"

              onClick={(e) => {

                e.stopPropagation();

                onDelete(expense);

              }}

            >

              <Trash2 className="h-4 w-4 ml-2" />

              حذف

            </DropdownMenuItem>

          </>

        )}

        {expense.status === POSTED && (

          <DropdownMenuItem

            className="text-destructive focus:text-destructive"

            onClick={(e) => {

              e.stopPropagation();

              onVoid(expense);

            }}

          >

            <Ban className="h-4 w-4 ml-2" />

            إلغاء المصروف

          </DropdownMenuItem>

        )}

      </DropdownMenuContent>

    </DropdownMenu>

  );

}

