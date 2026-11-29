import {Field, FieldGroup, FieldLabel} from "@/components/ui/field.tsx";
import {Checkbox} from "@/components/ui/checkbox.tsx";

interface FilePermissionCheckboxProps {
    permission: string
    updateCallback: (permission: string) => void
}

export function FilePermissionCheckbox({permission, updateCallback}: FilePermissionCheckboxProps) {
    
    function replaceAt(str: string, index: number, char: string): string {
        if (index < 0 || index >= str.length) return str;
        return str.slice(0, index) + char + str.slice(index + 1);
    }
    
    return (
        <>
            <FieldGroup>
                <Field>
                    <FieldLabel>Owner</FieldLabel>
                    <div className="flex flex-row gap-8">
                        <div className="flex flex-row gap-2">
                            <Checkbox
                                disabled={permission.length < 10}
                                checked={permission.charAt(1) !== '-'}
                                onCheckedChange={(checked) =>
                                    updateCallback(replaceAt(permission, 1, checked ? 'r' : '-'))}
                            />
                            Read
                        </div>
                        <div className="flex flex-row gap-2">
                            <Checkbox
                                disabled={permission.length < 10}
                                checked={permission.charAt(2) !== '-'}
                                onCheckedChange={(checked) =>
                                    updateCallback(replaceAt(permission, 2, checked ? 'w' : '-'))}
                            />
                            Write
                        </div>
                        <div className="flex flex-row gap-2">
                            <Checkbox
                                disabled={permission.length < 10}
                                checked={permission.charAt(3) !== '-'}
                                onCheckedChange={(checked) =>
                                    updateCallback(replaceAt(permission, 3, checked ? 'x' : '-'))}
                            />
                            Execute
                        </div>
                    </div>
                </Field>
                <Field>
                    <FieldLabel>Group</FieldLabel>
                    <div className="flex flex-row gap-8">
                        <div className="flex flex-row gap-2">
                            <Checkbox
                                disabled={permission.length < 10}
                                checked={permission.charAt(4) !== '-'}
                                onCheckedChange={(checked) =>
                                    updateCallback(replaceAt(permission, 4, checked ? 'r' : '-'))}
                            />
                            Read
                        </div>
                        <div className="flex flex-row gap-2">
                            <Checkbox
                                disabled={permission.length < 10}
                                checked={permission.charAt(5) !== '-'}
                                onCheckedChange={(checked) =>
                                    updateCallback(replaceAt(permission, 5, checked ? 'w' : '-'))}
                            />
                            Write
                        </div>
                        <div className="flex flex-row gap-2">
                            <Checkbox
                                disabled={permission.length < 10}
                                checked={permission.charAt(6) !== '-'}
                                onCheckedChange={(checked) =>
                                    updateCallback(replaceAt(permission, 6, checked ? 'x' : '-'))}
                            />
                            Execute
                        </div>
                    </div>
                </Field>
                <Field>
                    <FieldLabel>Others</FieldLabel>
                    <div className="flex flex-row gap-8">
                        <div className="flex flex-row gap-2">
                            <Checkbox
                                disabled={permission.length < 10}
                                checked={permission.charAt(7) !== '-'}
                                onCheckedChange={(checked) =>
                                    updateCallback(replaceAt(permission, 7, checked ? 'r' : '-'))}
                            />
                            Read
                        </div>
                        <div className="flex flex-row gap-2">
                            <Checkbox
                                disabled={permission.length < 10}
                                checked={permission.charAt(8) !== '-'}
                                onCheckedChange={(checked) =>
                                    updateCallback(replaceAt(permission, 8, checked ? 'w' : '-'))}
                            />
                            Write
                        </div>
                        <div className="flex flex-row gap-2">
                            <Checkbox
                                disabled={permission.length < 10}
                                checked={permission.charAt(9) !== '-'}
                                onCheckedChange={(checked) =>
                                    updateCallback(replaceAt(permission, 9, checked ? 'x' : '-'))}
                            />
                            Execute
                        </div>
                    </div>
                </Field>
            </FieldGroup>
        </>
    )
}