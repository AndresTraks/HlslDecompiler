ps_2_0
def c0, 1.57072878, -2, 3.14159274, 1.57079637
def c1, 1, -0.0187292993, 0.0742610022, -0.212114394
def c2, 0, 1, 0, 0
dcl t0
abs r0.w, t0.x
mad r0.x, r0.w, c1.y, c1.z
mad r0.x, r0.x, r0.w, c1.w
mad r0.x, r0.x, r0.w, c0.x
add r0.y, -r0.w, c1.x
rsq r0.y, r0.y
rcp r0.y, r0.y
mul r0.x, r0.y, r0.x
mad r0.y, r0.x, c0.y, c0.z
cmp r0.z, t0.x, c2.x, c2.y
mad r0.x, r0.y, r0.z, r0.x
add r0.x, -r0.x, c0.w
abs r1.w, t0.z
mad r1.x, r1.w, c1.y, c1.z
mad r1.x, r1.x, r1.w, c1.w
mad r1.x, r1.x, r1.w, c0.x
add r1.y, -r1.w, c1.x
rsq r1.y, r1.y
rcp r1.y, r1.y
mul r1.x, r1.y, r1.x
mad r1.y, r1.x, c0.y, c0.z
cmp r1.z, t0.z, c2.x, c2.y
mad r1.x, r1.y, r1.z, r1.x
add r0.z, -r1.x, c0.w
abs r1.x, t0.y
mad r1.y, r1.x, c1.y, c1.z
mad r1.y, r1.y, r1.x, c1.w
mad r1.y, r1.y, r1.x, c0.x
add r1.x, -r1.x, c1.x
rsq r1.x, r1.x
rcp r1.x, r1.x
mul r1.x, r1.x, r1.y
mad r1.y, r1.x, c0.y, c0.z
cmp r1.z, t0.y, c2.x, c2.y
mad r0.y, r1.y, r1.z, r1.x
abs r1.x, t0.w
mad r1.y, r1.x, c1.y, c1.z
mad r1.y, r1.y, r1.x, c1.w
mad r1.y, r1.y, r1.x, c0.x
add r1.x, -r1.x, c1.x
rsq r1.x, r1.x
rcp r1.x, r1.x
mul r1.x, r1.x, r1.y
mad r1.y, r1.x, c0.y, c0.z
cmp r1.z, t0.w, c2.x, c2.y
mad r0.w, r1.y, r1.z, r1.x
mov oC0, r0
