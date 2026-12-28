int lightCount : register(i0);
float3 lightPos[8];
float4x4 world;

struct VS_OUT
{
	float4 position : POSITION;
	float4 color1 : COLOR1;
};

VS_OUT main(float4 position : POSITION)
{
	VS_OUT o;

	float3 t0 = mul(position, (float4x3)world);
	float3 t1 = normalize(-t0);
	float t2 = 0;
	for (int i = 0; i < lightCount; i++) {
		t2 += saturate(dot(normalize(lightPos[i] - t0), t1));
	}
	o.position = float4(t0, 1);
	o.color1 = t2;

	return o;
}
