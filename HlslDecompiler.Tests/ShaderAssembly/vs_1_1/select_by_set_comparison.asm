vs_1_1
def c6, 0.5, 1, 0.100000001, 0
def c7, 0.25, 0, 0, 0
dcl_position v0
dcl_texcoord v1
mov r0.x, c5.x
mad r0.x, v0.x, r0.x, c4.x
frc r1.y, r0.x
add r0.x, -r1.y, c6.y
add r0.y, -r0.x, r1.y
slt r0.z, r1.y, c6.x
mad r0.x, r0.z, r0.y, r0.x
mad r1.y, r0.x, c5.y, v0.y
mov r1.xzw, v0.xzw
dp4 oPos.x, r1, c0
dp4 oPos.y, r1, c1
dp4 oPos.z, r1, c2
dp4 oPos.w, r1, c3
sge oD0.z, r1.y, c5.w
mov r0.z, c6.z
mul r0.y, r0.z, c4.x
frc r2.y, r0.y
mov r1.x, r2.y
mov r1.y, c6.w
add oT0.xy, r1.xy, v1.xy
exp oD0.x, r0.x
max oD0.w, r0.x, c7.x
log oD0.y, c5.z
