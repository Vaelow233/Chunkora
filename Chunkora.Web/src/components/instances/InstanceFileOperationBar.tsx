import {Button} from "@/components/ui/button.tsx";
import {
    PiCopy,
    PiDownload, 
    PiKey,
    PiNotePencil,
    PiPencil,
    PiScissors,
    PiTrash
} from "react-icons/pi";
import type {FileObjectDto} from "@/types/instance.ts";
import {Dialog, DialogHeader, DialogTitle, DialogFooter, DialogClose, DialogContent} from "../ui/dialog";
import { FilePermissionCheckbox } from "./FilePermissionCheckbox";
import {Field, FieldGroup, FieldLabel } from "../ui/field";
import { Input } from "../ui/input";
import {toast} from "@/components/ui/toast.tsx";
import * as instanceApi from "@/api/instance.ts";
import {useState} from "react";
import { formatToNumber } from "@/utils/file-permission";
import {useQueryClient} from "@tanstack/react-query";

interface InstanceFileOperationBarProps {
    id: string
    directory: string[]
    file: FileObjectDto
    page: number
    editFile: (name: string) => void
    setCopyInfo: (path: string, name: string) => void
    setMoveInfo: (path: string, name: string) => void
}

export function InstanceFileOperationBar({id, directory, file, page, editFile, setCopyInfo, setMoveInfo}: InstanceFileOperationBarProps) {
    const queryClient = useQueryClient()
    
    const [openRename, setOpenRename] = useState(false)
    const [originName, setOriginName] = useState("")
    const [newName, setNewName] = useState("")
    const [renaming, setRenaming] = useState(false)

    const [openChangePermission, setOpenChangePermission] = useState(false)
    const [changePermissionObject, setChangePermissionObject] = useState("")
    const [objectPermission, setObjectPermission] = useState("")
    const [changingPermission, setChangingPermission] = useState(false)

    const refresh = async () => {
        await queryClient.invalidateQueries({
            queryKey: ["instance", id, "files", directory, page],
        })
    }
    
    const download = async (name: string) => {
        try {
            await instanceApi.downloadFile(id, "./" + [...directory, name].join("/"))
        } catch (e) {
            toast.add({
                type: "error",
                title: "Failed to download file",
                description: (e instanceof Error ? e.message : String(e)),
            })
        }
    }
    
    const deleteObject = async (name: string) => {
        if (!name) {
            toast.add({
                type: "error",
                title: "Failed to delete object.",
                description: "The name of the object should be non-empty.",
            })
            return
        }
        try {
            await instanceApi.deleteObject(id, "./" + directory.join("/"), name)
            toast.add({
                type: "success",
                title: `Delete object ${name} successfully.`,
            })
            await refresh()
        } catch (e) {
            toast.add({
                type: "error",
                title: "Failed to delete object.",
                description: (e instanceof Error ? e.message : String(e)),
            })
        }
    }
    
    const rename = async () => {
        if (!originName || !newName || originName === newName) {
            toast.add({
                type: "error",
                title: "Failed to rename object.",
                description: "The old name and new name of the object should be non-empty and different.",
            })
            return
        }
        setRenaming(true)
        try {
            await instanceApi.renameObject(id, "./" + directory.join("/"), originName, newName)
            toast.add({
                type: "success",
                title: `Rename object ${originName} successfully.`,
            })
            setOpenRename(false)
            setOriginName("")
            setNewName("")
            await refresh()
        } catch (e) {
            toast.add({
                type: "error",
                title: "Failed to rename object.",
                description: (e instanceof Error ? e.message : String(e)),
            })
        } finally {
            setRenaming(false)
        }
    }

    const changePermission = async () => {
        if (!changePermissionObject || !objectPermission) {
            toast.add({
                type: "error",
                title: "Failed to change permission of the object.",
                description: "The name and permission of the object should be non-empty.",
            })
            return
        }
        setChangingPermission(true)
        try {
            await instanceApi.changeObjectPermission(id, "./" + directory.join("/"), changePermissionObject,
                formatToNumber(objectPermission))
            toast.add({
                type: "success",
                title: `Rename object ${changePermissionObject} successfully.`,
            })
            setOpenChangePermission(false)
            setChangePermissionObject("")
            setObjectPermission("")
            await refresh()
        } catch (e) {
            toast.add({
                type: "error",
                title: "Failed to change permission of the object.",
                description: (e instanceof Error ? e.message : String(e)),
            })
        } finally {
            setChangingPermission(false)
        }
    }

    const openRenameDialog = (name: string) => {
        setOriginName(name)
        setNewName(name)
        setOpenRename(true)
    }

    const openChangePermissionDialog = (name: string, permission: string) => {
        setChangePermissionObject(name)
        setObjectPermission(permission)
        setOpenChangePermission(true)
    }
    
    return (
        <>
            <div className="flex flex-row gap-2">
                {
                    file.type !== "file" ? <></> : (
                        <>
                            {
                                file.sizeBytes > 1024 * 1024 * 20 ? <></> : (
                                    <Button
                                        variant="outline"
                                        size="icon-sm"
                                        className="hover:text-primary"
                                        onClick={() => editFile(file.name)}
                                    >
                                        <PiPencil />
                                    </Button>
                                )
                            }
                            <Button
                                variant="outline"
                                size="icon-sm"
                                className="hover:text-primary"
                                onClick={() => download(file.name)}
                            >
                                <PiDownload />
                            </Button>
                        </>
                    )
                }
                <Button
                    variant="outline"
                    size="icon-sm"
                    className="hover:text-primary"
                    onClick={() => setCopyInfo("./" + directory.join("/"), file.name)}
                >
                    <PiCopy />
                </Button>
                <Button
                    variant="outline"
                    size="icon-sm"
                    className="hover:text-primary"
                    onClick={() => setMoveInfo("./" + directory.join("/"), file.name)}
                >
                    <PiScissors />
                </Button>
                <Button
                    variant="outline"
                    size="icon-sm"
                    className="hover:text-primary"
                    onClick={() => openRenameDialog(file.name)}
                    disabled={renaming}
                >
                    {/* Place the dialog outside to prevent opening many dialogs at the same time*/}
                    <PiNotePencil />
                </Button>
                <Button
                    variant="outline"
                    size="icon-sm"
                    className="hover:text-primary"
                    onClick={() => openChangePermissionDialog(file.name, file.permission)}
                    disabled={renaming}
                >
                    {/* Place the dialog outside to prevent opening many dialogs at the same time*/}
                    <PiKey />
                </Button>
                <Button
                    variant="outline"
                    size="icon-sm"
                    className="hover:text-destructive"
                    onClick={() => deleteObject(file.name)}
                >
                    <PiTrash />
                </Button>
            </div>
            <Dialog open={openRename} onOpenChange={setOpenRename}>
                <DialogContent>
                    <DialogHeader>
                        <DialogTitle>Rename</DialogTitle>
                    </DialogHeader>
                    <FieldGroup>
                        <Field>
                            <FieldLabel>New Name</FieldLabel>
                            <Input value={newName}
                                   onChange={(event) => setNewName(event.target.value)}
                                   type="text" />
                        </Field>
                    </FieldGroup>
                    <DialogFooter>
                        <DialogClose render={<Button variant="outline">Cancel</Button>} />
                        <Button
                            type="submit"
                            onClick={rename}
                            disabled={renaming}
                        >
                            Rename
                        </Button>
                    </DialogFooter>
                </DialogContent>
            </Dialog>
            <Dialog open={openChangePermission} onOpenChange={setOpenChangePermission}>
                <DialogContent>
                    <DialogHeader>
                        <DialogTitle>Change Permission</DialogTitle>
                    </DialogHeader>
                    <FilePermissionCheckbox
                        permission={objectPermission}
                        updateCallback={(perm) => setObjectPermission(perm)}
                    />
                    <DialogFooter>
                        <DialogClose render={<Button variant="outline">Cancel</Button>} />
                        <Button
                            type="submit"
                            onClick={changePermission}
                            disabled={changingPermission || objectPermission.length < 10}
                        >
                            Change
                        </Button>
                    </DialogFooter>
                </DialogContent>
            </Dialog>
        </>
    )
}