float4 tangent;
float4 binormal;
float4 light;
float4 eye;

struct VS_IN
{
	float3 normal : NORMAL;
	float4 position : POSITION;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 light : LIGHT;
	float3 view : VIEW;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float3 t0 = normalize(i.normal);
	float3 t1 = cross(t0, tangent.xyz);
	float3 t2 = normalize(t1);
	float3 t3 = cross(t0, binormal.xyz);
	float3 t4 = normalize(t3);
	float3 t5 = light.xyz - i.position.xyz;
	float3 t6 = eye.xyz - i.position.xyz;
	float t7 = abs(dot(t0, binormal.xyz));
	float t8 = abs(dot(t0, tangent.xyz));
	float3 t9;
	float3 t10;
	if (t8 < t7) {
		t9 = cross(t2, t0);
		t10 = t2;
	} else {
		t9 = t4;
		t10 = cross(t4, t0);
	}
	o.sv_position = i.position;
	o.light = float3(dot(t9, t5), dot(t10, t5), dot(t0, t5));
	o.view = float3(dot(t9, t6), dot(t10, t6), dot(t0, t6));

	return o;
}
