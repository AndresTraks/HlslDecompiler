ps_3_0
def c1, 0, 1, 0.166666672, 0
def c2, 0.100000001, -0.699999988, -0.5, 0
def c3, 0.800000012, -0.100000001, -0.200000003, -0.899999976
def c4, -0.600000024, 0.200000003, 0.300000012, 0.699999988
dcl_texcoord v0.xyz
dcl_2d s0
mov r0.x, c0.x
mad r1, r0.x, c4, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
add r0.y, -r1.x, v0.z
add r0.z, -r2.x, v0.z
cmp r0.yz, r0.yz, c1.xx, c1.yy
add r0.y, r0.y, r0.z
mad r1, r0.x, c3, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
add r0.z, -r1.x, v0.z
add r0.w, -r2.x, v0.z
cmp r0.zw, r0.zw, c1.xx, c1.yy
add r0.y, r0.w, r0.y
add r0.y, r0.z, r0.y
mad r1, r0.x, c2.xxyz, v0.xyxy
texld r2, r1.xy, s0
texld r1, r1.zw, s0
add r0.x, -r1.x, v0.z
add r0.z, -r2.x, v0.z
cmp r0.xz, r0.xz, c1.xx, c1.yy
add r0.y, r0.z, r0.y
add r0.x, r0.x, r0.y
mul oC0, r0.x, c1.z
