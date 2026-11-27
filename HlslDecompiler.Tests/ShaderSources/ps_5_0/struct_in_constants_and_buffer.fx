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
	float4 t0 = lights[(uint)sv_position.x].color;
	float3 t1 = lights[(uint)sv_position.x].direction;
	float t2 = dot(sun.direction, t1);
	return sun.color * t2 + t0;
}
