vs_2_0
def c9, 0, 0, 1, 0
def c10, 0.159154937, 0.5, 6.28318548, -3.14159274
def c11, -0.00000155009923, -0.0000217013894, 0.00260416674, 0.000260416680
def c12, -0.0208333340, -0.125, 1, 0.5
defi i0, 4, 0, 1, 0
dcl_position v0
mov r0.xyz, c9.yyy
loop aL, i0
mul r1.xy, v0.xz, c4[aL].xy
add r0.w, r1.y, r1.x
mov r1.w, c4[aL].w
mul r1.x, r1.w, c8.x
add r0.w, r0.w, r1.x
mad r0.w, r0.w, c10.x, c10.y
frc r0.w, r0.w
mad r0.w, r0.w, c10.z, c10.w
sincos r1.xy, r0.ww, c11.xy, c12.xy
mul r1.xy, r1.yx, c4[aL].zz
add r0.y, r0.y, r1.x
mad r0.xz, r1.yy, c4[aL].xy, r0.xz
endloop
add r1.y, r0.y, v0.y
mad r1.xzw, v0.xzx, c9.zzy, c9.yyz
dp4 oPos.w, r1, c3
mov r0.xz, -r0.xz
mov r0.y, c9.z
dp3 r0.w, r0.xyz, r0.xyz
rsq r0.w, r0.w
mul oT0.xyz, r0.www, r0.xyz
dp4 oPos.x, r1, c0
dp4 oPos.y, r1, c1
dp4 oPos.z, r1, c2
