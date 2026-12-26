float4x4 wvp;
float4 waves[4];
float time;

struct VS_OUT
{
	float4 position : POSITION;
	float3 texcoord : TEXCOORD;
};

VS_OUT main(float4 position : POSITION)
{
	VS_OUT o;

	float2 t0 = 0;
	float t1 = 0;
	[loop]
	for (int i = 0; i < 4; i++) {
		float t2 = waves[i].w * time + dot(position.xz, waves[i].xy);
		float t3 = cos(t2) * waves[i].z;
		t0 += t3 * waves[i].xy;
		t1 += sin(t2) * waves[i].z;
	}
	o.position = mul(float4(position.x, t1 + position.y, position.z, 1), wvp);
	o.texcoord = normalize(float3(-t0.x, 1, -t0.y));

	return o;
}
