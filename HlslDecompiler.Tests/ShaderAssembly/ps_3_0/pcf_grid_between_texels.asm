ps_3_0
def c1, 0.0625, 0, 0, 0
def c2, -1.5, -0.5, 0, 1
def c3, 0.5, -1.5, 1.5, -0.5
dcl_texcoord v0.xyz
dcl_2d s0
mov r0.xy, c2.xy
mad r1, c0.xyxy, r0.xxyx, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
add r0.z, -r1.x, v0.z
add r0.w, -r2.x, v0.z
cmp r0.zw, r0.zw, c2.zz, c2.ww
add r0.z, r0.z, r0.w
mov r1.xy, c0.xy
mad r2, r1.xyxy, c3.xyzy, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
add r0.w, -r2.x, v0.z
cmp r0.w, r0.w, c2.z, c2.w
add r1.z, -r3.x, v0.z
cmp r1.z, r1.z, c2.z, c2.w
add r0.z, r0.z, r1.z
add r0.z, r0.w, r0.z
mad r2, c0.xyxy, r0.xyyy, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
add r0.w, -r2.x, v0.z
cmp r0.w, r0.w, c2.z, c2.w
add r1.z, -r3.x, v0.z
cmp r1.z, r1.z, c2.z, c2.w
add r0.z, r0.z, r1.z
add r0.z, r0.w, r0.z
mad r2, r1.xyxy, c3.xwzw, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
add r0.w, -r2.x, v0.z
cmp r0.w, r0.w, c2.z, c2.w
add r1.z, -r3.x, v0.z
cmp r1.z, r1.z, c2.z, c2.w
add r0.z, r0.z, r1.z
add r0.z, r0.w, r0.z
mad r2, r1.xyxy, c3.yxwx, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
add r0.w, -r2.x, v0.z
cmp r0.w, r0.w, c2.z, c2.w
add r1.z, -r3.x, v0.z
cmp r1.z, r1.z, c2.z, c2.w
add r0.z, r0.z, r1.z
add r0.z, r0.w, r0.z
mad r2, c0.xyxy, -r0.yyxy, v0.xyxy
texld r3, r2.xy, s0
texld r2, r2.zw, s0
add r0.w, -r2.x, v0.z
cmp r0.w, r0.w, c2.z, c2.w
add r1.z, -r3.x, v0.z
cmp r1.z, r1.z, c2.z, c2.w
add r0.z, r0.z, r1.z
add r0.z, r0.w, r0.z
mad r1, r1.xyxy, c3.yzwz, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
add r0.w, -r1.x, v0.z
cmp r0.w, r0.w, c2.z, c2.w
add r1.x, -r2.x, v0.z
cmp r1.x, r1.x, c2.z, c2.w
add r0.z, r0.z, r1.x
add r0.z, r0.w, r0.z
mad r1, c0.xyxy, -r0.yxxx, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
add r0.x, -r1.x, v0.z
add r0.y, -r2.x, v0.z
cmp r0.xy, r0.xy, c2.zz, c2.ww
add r0.y, r0.y, r0.z
add r0.x, r0.x, r0.y
mul oC0, r0.x, c1.x
