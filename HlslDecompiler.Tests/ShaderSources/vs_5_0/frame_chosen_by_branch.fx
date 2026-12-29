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
	bool t5 = abs(dot(t0, tangent.xyz)) < abs(dot(t0, binormal.xyz));
	float3 t6;
	float3 t7;
	if (t5) {
		t6 = cross(t2, t0);
		t7 = t2;
	} else {
		t6 = t4;
		t7 = cross(t4, t0);
	}
	o.sv_position = i.position;
	o.light = mul(float3x3(t6, t7, t0), light.xyz - i.position.xyz);
	o.view = mul(float3x3(t6, t7, t0), eye.xyz - i.position.xyz);

	return o;
}
