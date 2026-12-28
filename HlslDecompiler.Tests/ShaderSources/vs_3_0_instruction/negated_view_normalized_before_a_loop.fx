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

	float4 r0;
	float4 r1;
	float3 r2;
	float3 r3;
	r0.x = dot(position, transpose(world)[0]);
	r0.y = dot(position, transpose(world)[1]);
	r0.z = dot(position, transpose(world)[2]);
	r1.xyz = normalize(-r0.xyz);
	r0.w = 0;
	for (int i0 = 0; i0 < lightCount; i0++) {
		r2 = -r0.xyz + lightPos[i0].xyz;
		r3 = normalize(r2.xyz);
		r1.w = saturate(dot(r3.xyz, r1.xyz));
		r0.w = r0.w + r1.w;
	}
	o.color1 = r0.w;
	o.position.xyz = r0.xyz;
	o.position.w = 1;

	return o;
}
