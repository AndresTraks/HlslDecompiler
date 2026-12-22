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
	float3 t0 = float3(i.texcoord1.xy / i.texcoord1.z * scale.xx, 1) / (float)steps;
	float t1 = hmap.SampleLevel(lin, i.texcoord, 0).x;
	float t2 = 0;
	float2 t3 = i.texcoord;
	while (t2 < t1) {
		t2 += t0.z;
		t3 -= t0.xy;
		t1 = hmap.SampleLevel(lin, t3, 0).x;
	}
	return float4(t3, t2, 1);
}
