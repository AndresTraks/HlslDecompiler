int count : register(i0);
float4 colors[8];

struct PS_IN
{
	float texcoord : TEXCOORD;
	float vface : VFACE;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float3 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	r0.x = (i.vface > 0) ? 1 : -1;
	r1 = 0;
	r0.y = 0;
	for (int i0 = 0; i0 < count; i0++) {
		r2 = r0.y + float4(-0, -1, -2, -3);
		r3 = r0.y + float4(-4, -5, -6, -7);
		r0.z = 0;
		r4 = (-abs(r2.x) >= 0) ? colors[0] : r0.z;
		r4 = (-abs(r2.y) >= 0) ? colors[1] : r4;
		r4 = (-abs(r2.z) >= 0) ? colors[2] : r4;
		r2 = (-abs(r2.w) >= 0) ? colors[3] : r4;
		r2 = (-abs(r3.x) >= 0) ? colors[4] : r2;
		r2 = (-abs(r3.y) >= 0) ? colors[5] : r2;
		r2 = (-abs(r3.z) >= 0) ? colors[6] : r2;
		r2 = (-abs(r3.w) >= 0) ? colors[7] : r2;
		r0.z = r0.y * 0.125 + -i.texcoord.x;
		r0.z = (r0.z >= 0) ? 0 : 1;
		r1 = r2.zyxw * r0.z + r1;
		r0.y = r0.y + 1;
	}
	o = (-r0.x >= 0) ? r1 : r1.zyxw;

	return o;
}
