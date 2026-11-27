struct Light
{
	float4 color;
	float3 direction;
};

cbuffer Scene : register(b0)
{
	Light sun;
};

StructuredBuffer<Light> lights : register(t0);

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	float4 r1;
	r0.x = (uint)sv_position.x;
	r0.yzw = asint(lights[r0.x].direction);
	r1 = lights[r0.x].color;
	r0.x = asint(dot(sun.direction.xyz, asfloat(r0.yzw)));
	o = sun.color * asfloat(r0.x) + r1;

	return o;
}
