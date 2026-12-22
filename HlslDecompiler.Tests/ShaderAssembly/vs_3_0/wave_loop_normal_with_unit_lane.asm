vs_3_0
def c8, 0.159154937, 0.5, 6.28318548, -3.14159274
def c9, 0, 0, 1, 0
defi i0, 3, 0, 1, 0
dcl_position v0
dcl_position o0
dcl_texcoord o1.xyz
mov r0.xz, c9.yy
mov r1.y, v0.y
loop aL, i0
mul r2.xy, v0.xz, c4[aL].xy
add r0.w, r2.y, r2.x
mul r0.w, r0.w, c4[aL].z
add r0.w, r0.w, c7.x
mad r0.w, r0.w, c8.x, c8.y
frc r0.w, r0.w
mad r0.w, r0.w, c8.z, c8.w
sincos r2.xy, r0.ww
mul r2.xy, r2.yx, c4[aL].ww
add r1.y, r1.y, r2.x
mul r0.w, r2.y, c4[aL].z
mad r0.xz, r0.ww, -c4[aL].xy, r0.xz
endloop
mad r1.xzw, v0.xzx, c9.zzy, c9.yyz
dp4 o0.x, r1, c0
dp4 o0.y, r1, c1
dp4 o0.z, r1, c2
dp4 o0.w, r1, c3
mov r0.y, c9.z
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul o1.xyz, r0.www, r0.xyz
