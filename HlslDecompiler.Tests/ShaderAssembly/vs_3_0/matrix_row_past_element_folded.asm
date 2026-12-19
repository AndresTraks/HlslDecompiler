vs_3_0
def c32, 4, 1, 0, 0
dcl_position v0
dcl_blendindices v1
dcl_position o0
slt r0.x, v1.x, -v1.x
frc r0.y, v1.x
add r0.z, -r0.y, v1.x
slt r0.y, -r0.y, r0.y
mad r0.x, r0.x, r0.y, r0.z
mul r0.y, r0.x, c32.x
add r0.x, r0.x, c32.y
mul r0.x, r0.x, c32.x
mova a0.x, r0.y
dp4 o0.y, v0, c6[a0.x]
mova a0.x, r0.y
dp4 o0.x, v0, c2[a0.x]
mov o0.zw, c32.zy
