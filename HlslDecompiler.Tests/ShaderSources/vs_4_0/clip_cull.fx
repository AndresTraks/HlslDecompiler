float4x4 wvp;
float4 planes[2];

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float sv_clipdistance : SV_ClipDistance;
	float sv_culldistance : SV_CullDistance;
};

VS_OUT main(float4 position : POSITION)
{
	VS_OUT o;

	o.sv_position = mul(position, wvp);
	o.sv_clipdistance = dot(position, planes[0]);
	o.sv_culldistance = dot(position, planes[1]);

	return o;
}
