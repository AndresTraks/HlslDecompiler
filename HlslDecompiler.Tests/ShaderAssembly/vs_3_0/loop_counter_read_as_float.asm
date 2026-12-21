vs_3_0
def c9, 0.5, 0, 0, 1
def c10, 0.25, 0, 0, 0
defi i0, 4, 0, 1, 0
dcl_position v0
dcl_normal v1
dcl_texcoord v2
dcl_2d s0
dcl_position o0
dcl_texcoord o1.xyz
add r0.x, c9.x, v2.x
rcp r0.y, c8.x
mul r0.x, r0.y, r0.x
mov r0.zw, c9.yy
mov r1.xyz, v0.xyz
mov r2.x, c9.y
loop aL, i0
add r2.xy, r2.xx, c9.wx
mul r0.y, r2.y, c10.x
texldl r3, r0, s0
mul r2.yzw, r3.xyz, c4[aL].xxx
add r1.xyz, r1.xyz, r2.yzw
endloop
mov r1.w, c9.w
dp4 o0.x, r1, c0
dp4 o0.y, r1, c1
dp4 o0.z, r1, c2
dp4 o0.w, r1, c3
mov o1.xyz, v1.xyz
