vs_3_0
def c3, 1, 0, 0, 0
dcl_position v0
dcl_texcoord v1
dcl_position o0
mov r0.x, c0.w
mov r0.y, c1.w
mov r0.z, c2.w
mad r1, v0.xyzx, c3.xxxy, c3.yyyx
dp4 r2.x, r1, c0
dp4 r2.y, r1, c1
dp4 r2.z, r1, c2
add r0.xyz, r0.xyz, -r2.xyz
dp4 r1.x, v1, c0
dp4 r1.y, v1, c1
dp4 r1.z, v1, c2
dp3 o0.x, r1.xyz, r0.xyz
mov o0.yzw, c3.yyy
