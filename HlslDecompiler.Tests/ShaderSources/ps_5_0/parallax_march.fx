float scale;
int steps;

SamplerState lin;
Texture2D hmap;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t0 = i.texcoord1.xy / i.texcoord1.z * scale / (float)steps;
	float t1 = 1 / (float)steps;
	float t2 = hmap.SampleLevel(lin, i.texcoord, 0).x;
	float t3 = 0;
	float2 t4 = i.texcoord;
	while (t3 < t2) {
		t3 += t1;
		t4 -= t0;
		t2 = hmap.SampleLevel(lin, t4, 0).x;
	}
	return float4(t4, t3, 1);
}
