float heightScale;
int steps;
sampler2D heightMap;
sampler2D colorMap;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : COLOR
{
	float3 t0 = float3(i.texcoord1.xy / length(i.texcoord1) * heightScale.xx, 1.0 / steps);
	float t1 = tex2Dlod(heightMap, float4(i.texcoord, 0, 0)).x;
	float t2 = 1;
	float t3 = 0;
	float2 t4 = i.texcoord;
	while (t1 < t2 && t3 < steps) {
		t4 += t0.xy * -t0.z;
		t1 = tex2Dlod(heightMap, float4(t4, 0, 0)).x;
		t3++;
		t2 -= t0.z;
	}
	return tex2D(colorMap, t4);
}
