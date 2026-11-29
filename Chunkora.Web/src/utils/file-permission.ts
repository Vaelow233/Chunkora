function formatPartToNumber(part: string): number {
    let number = 0;
    if (part.charAt(0) === 'r') {
        number += 4;
    }
    if (part.charAt(1) === 'w') {
        number += 2;
    }
    if (part.charAt(2) === 'x') {
        number += 1;
    }
    return number;
}

export function formatToNumber(permission: string): number {
    if (permission.length == 10) {
        permission = permission.substring(1);
    }
    const owner = formatPartToNumber(permission.substring(0, 3))
    const group = formatPartToNumber(permission.substring(3, 6))
    const others = formatPartToNumber(permission.substring(6, 9))
    return (owner << 6) | (group << 3) | others;
}