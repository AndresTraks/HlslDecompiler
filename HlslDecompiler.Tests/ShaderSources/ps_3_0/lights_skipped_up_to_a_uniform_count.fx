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
	float t0 = 0;
	float4 t1 = 0;
	while (t0 < count) {
		float3 t2 = lights[t0].xyz - i.texcoord2;
		float t3 = dot(t2, t2);
		float t4 = lights[t0].w;
		float t5 = t4 >= t3 ? t0 : t0 + 1;
		if (!(t4 < t3)) {
			t2.x = dot(i.texcoord1, t2 * rsqrt(t3));
			t5 = t2.x <= 0 ? t5 + 1 : t5;
			if (!(t2.x <= 0)) {
				t1 += t2.x * colors[t5];
				if (t1.w > 4) {
					break;
				}
			}
		}
		t0 = t5 + 1;
	}
	return t1 * tex2D(s, i.texcoord);
}
