float4 lights[8];
float4 colors[8];
int count;
sampler2D s;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
	float3 texcoord2 : TEXCOORD2;
};

float4 main(PS_IN i) : COLOR
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	float4 r5;
	r0 = 0;
	r1.x = 0;
	for (int i0 = 0; i0 < count; i0++) {
		if (r1.x >= count.x) break;
		r2 = r1.x + float4(-0, -1, -2, -3);
		r3 = r1.x + float4(-4, -5, -6, -7);
		r4.x = 0;
		r5 = (-abs(r2.x) >= 0) ? lights[0] : r4.x;
		r5 = (-abs(r2.y) >= 0) ? lights[1] : r5;
		r5 = (-abs(r2.z) >= 0) ? lights[2] : r5;
		r2 = (-abs(r2.w) >= 0) ? lights[3] : r5;
		r2 = (-abs(r3.x) >= 0) ? lights[4] : r2;
		r2 = (-abs(r3.y) >= 0) ? lights[5] : r2;
		r2 = (-abs(r3.z) >= 0) ? lights[6] : r2;
		r2 = (-abs(r3.w) >= 0) ? lights[7] : r2;
		r1.yzw = r2.xyz + -i.texcoord2.xyz;
		r2.x = dot(r1.yzw, r1.yzw);
		r2.y = -r2.x + r2.w;
		r2.z = r1.x + 1;
		r2.y = (r2.y >= 0) ? r1.x : r2.z;
		if (r2.w < r2.x) {
		} else {
			r2.x = rsqrt(r2.x);
			r1.yzw = r1.yzw * r2.xxx;
			r1.y = dot(i.texcoord1.xyz, r1.yzw);
			r1.z = r2.y + 1;
			r2.y = (-r1.y >= 0) ? r1.z : r2.y;
			if (-r1.y >= 0) {
			} else {
				r3 = r2.y + float4(-0, -1, -2, -3);
				r5 = r2.y + float4(-4, -5, -6, -7);
				r4 = (-abs(r3.x) >= 0) ? colors[0] : r4.x;
				r4 = (-abs(r3.y) >= 0) ? colors[1] : r4;
				r4 = (-abs(r3.z) >= 0) ? colors[2] : r4;
				r3 = (-abs(r3.w) >= 0) ? colors[3] : r4;
				r3 = (-abs(r5.x) >= 0) ? colors[4] : r3;
				r3 = (-abs(r5.y) >= 0) ? colors[5] : r3;
				r3 = (-abs(r5.z) >= 0) ? colors[6] : r3;
				r3 = (-abs(r5.w) >= 0) ? colors[7] : r3;
				r3 = r3 * r1.y + r0;
				if (4 < r3.w) {
					r0 = r3;
					break;
				}
				r0 = r3;
			}
		}
		r1.x = r2.y + 1;
	}
	r1 = tex2D(s, i.texcoord.xy);
	o = r0 * r1;

	return o;
}
