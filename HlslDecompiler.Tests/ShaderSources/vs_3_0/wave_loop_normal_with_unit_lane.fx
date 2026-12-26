float4x4 viewProj;
float4 waves[3];
float time;

struct VS_OUT
{
	float4 position : POSITION;
	float3 texcoord : TEXCOORD;
};

VS_OUT main(float4 position : POSITION)
{
	VS_OUT o;

	float t0 = position.y;
	float2 t1 = 0;
	[loop]
	for (int i = 0; i < 3; i++) {
		float t2 = dot(position.xz, waves[i].xy) * waves[i].z + time;
		float t3 = cos(t2) * waves[i].w * waves[i].z;
		t0 += sin(t2) * waves[i].w;
		t1 -= t3 * waves[i].xy;
	}
	o.position = mul(float4(position.x, t0, position.z, 1), viewProj);
	o.texcoord = normalize(float3(t1.x, 1, t1.y));

	return o;
}
