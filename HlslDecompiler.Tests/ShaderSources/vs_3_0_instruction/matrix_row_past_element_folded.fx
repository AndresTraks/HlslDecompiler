float4x4 m[8];

struct VS_IN
{
	float4 position : POSITION;
	float4 blendindices : BLENDINDICES;
};

float4 main(VS_IN i) : POSITION
{
	float4 o;

	float3 r0;
	int a0;
	r0.x = (i.blendindices.x < -i.blendindices.x) ? 1 : 0;
	r0.y = frac(i.blendindices.x);
	r0.z = -r0.y + i.blendindices.x;
	r0.y = (-r0.y < r0.y) ? 1 : 0;
	r0.x = r0.x * r0.y + r0.z;
	r0.y = r0.x * 4;
	r0.x = r0.x + 1;
	r0.x = r0.x * 4;
	a0 = r0.y;
	o.y = dot(i.position, transpose(m[a0 / 4 + 1])[2]);
	a0 = r0.y;
	o.x = dot(i.position, transpose(m[a0 / 4])[2]);
	o.zw = float2(0, 1);

	return o;
}
