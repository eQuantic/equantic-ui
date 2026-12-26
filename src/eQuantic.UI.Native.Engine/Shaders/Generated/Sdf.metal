#include <metal_stdlib>
#include <metal_math>
#include <metal_texture>
using namespace metal;

#line 90 "core"
struct vertexOutput_0
{
    float4 output_0 [[position]];
};


#line 8 "Sdf.slang"
struct DrawUniforms_0
{
    float4 inv0_0;
    float4 inv1_0;
    float4 rect_0;
    float4 radii_0;
    float4 colorA_0;
    float4 colorB_0;
    float4 gradient_0;
    float4 flags_0;
    float4 clipRect_0;
    float4 clipRadii_0;
};


#line 1084 "core"
struct KernelContext_0
{
    DrawUniforms_0 constant* u_0;
    texture2d<float, access::sample> colorTexture_0;
    texture2d<float, access::sample> coverageTexture_0;
    sampler textureSampler_0;
};


#line 230 "Sdf.slang"
[[vertex]] vertexOutput_0 fullscreen_vertex(uint vid_0 [[vertex_id]], DrawUniforms_0 constant* u_1 [[buffer(0)]], texture2d<float, access::sample> colorTexture_1 [[texture(1)]], texture2d<float, access::sample> coverageTexture_1 [[texture(0)]], sampler textureSampler_1 [[sampler(0)]])
{

#line 230
    thread KernelContext_0 kernelContext_0;

#line 230
    (&kernelContext_0)->u_0 = u_1;

#line 230
    (&kernelContext_0)->colorTexture_0 = colorTexture_1;

#line 230
    (&kernelContext_0)->coverageTexture_0 = coverageTexture_1;

#line 230
    (&kernelContext_0)->textureSampler_0 = textureSampler_1;


    array<float2, int(3)> positions_0 = { float2(-1.0f, -1.0f), float2(3.0f, -1.0f), float2(-1.0f, 3.0f) };

#line 233
    vertexOutput_0 _S1 = { float4(positions_0[vid_0], 0.0f, 1.0f) };
    return _S1;
}


#line 120
float sdRoundedRect_0(float2 p_0, float2 halfSize_0, float4 radii_1)
{

#line 120
    float r_0;


    if((p_0.x) >= 0.0f)
    {

#line 123
        if((p_0.y) >= 0.0f)
        {

#line 123
            r_0 = radii_1.z;

#line 123
        }
        else
        {

#line 123
            r_0 = radii_1.y;

#line 123
        }

#line 123
    }
    else
    {

#line 124
        if((p_0.y) >= 0.0f)
        {

#line 124
            r_0 = radii_1.w;

#line 124
        }
        else
        {

#line 124
            r_0 = radii_1.x;

#line 124
        }

#line 123
    }

    float2 q_0 = abs(p_0) - (halfSize_0 - float2(r_0) );


    return length(max(q_0, float2(0.0f) )) + min(max(q_0.x, q_0.y), 0.0f) - r_0;
}


float erfApprox_0(float x_0)
{
    float a_0 = abs(x_0);
    float d_0 = 1.0f + a_0 * (0.27839300036430359f + a_0 * (0.23038899898529053f + a_0 * (0.00097200000891462f + a_0 * 0.07810799777507782f)));
    float d_1 = d_0 * d_0;

    float r_1 = 1.0f - 1.0f / (d_1 * d_1);

#line 138
    float _S2;
    if(x_0 < 0.0f)
    {

#line 139
        _S2 = - r_1;

#line 139
    }
    else
    {

#line 139
        _S2 = r_1;

#line 139
    }

#line 139
    return _S2;
}

float cornerInset_0(float radius_0, float depth_0)
{

#line 142
    bool _S3;

    if(radius_0 <= 0.0f)
    {

#line 144
        _S3 = true;

#line 144
    }
    else
    {

#line 144
        _S3 = depth_0 <= 0.0f;

#line 144
    }

#line 144
    if(_S3)
    {

#line 144
        return 0.0f;
    }

#line 145
    float _S4 = min(depth_0, radius_0);
    return radius_0 - sqrt(max(0.0f, radius_0 * radius_0 - _S4 * _S4));
}



float shadowCoverage_0(float2 p_1, float2 halfSize_1, float4 radii_2, float blur_0, float deviceScale_0)
{
    float _S5 = halfSize_1.x;

#line 153
    bool _S6;

#line 153
    if(_S5 <= 0.0f)
    {

#line 153
        _S6 = true;

#line 153
    }
    else
    {

#line 153
        _S6 = (halfSize_1.y) <= 0.0f;

#line 153
    }

#line 153
    if(_S6)
    {

#line 153
        return 0.0f;
    }

#line 154
    if(blur_0 <= 0.0f)
    {

#line 154
        return clamp(0.5f - sdRoundedRect_0(p_1, halfSize_1, radii_2) * deviceScale_0, 0.0f, 1.0f);
    }
    float sigma_0 = max(blur_0 * deviceScale_0 / 2.0f, 0.28867512941360474f) / deviceScale_0;
    float k_0 = 1.0f / (sigma_0 * 1.41421353816986084f);
    float _S7 = radii_2.x;

#line 158
    if(_S7 <= 0.0f)
    {

#line 158
        _S6 = (radii_2.y) <= 0.0f;

#line 158
    }
    else
    {

#line 158
        _S6 = false;

#line 158
    }

#line 158
    if(_S6)
    {

#line 158
        _S6 = (radii_2.z) <= 0.0f;

#line 158
    }
    else
    {

#line 158
        _S6 = false;

#line 158
    }

#line 158
    if(_S6)
    {

#line 158
        _S6 = (radii_2.w) <= 0.0f;

#line 158
    }
    else
    {

#line 158
        _S6 = false;

#line 158
    }

#line 158
    if(_S6)
    {
        float _S8 = p_1.x;
        float _S9 = halfSize_1.y;

#line 161
        float _S10 = p_1.y;

#line 160
        return 0.25f * (erfApprox_0((_S5 - _S8) * k_0) - erfApprox_0((- _S5 - _S8) * k_0)) * (erfApprox_0((_S9 - _S10) * k_0) - erfApprox_0((- _S9 - _S10) * k_0));
    }


    float _S11 = halfSize_1.y;

#line 164
    float _S12 = p_1.y;

#line 164
    float _S13 = 3.0f * sigma_0;

#line 164
    float _S14 = max(- _S11, _S12 - _S13);
    float _S15 = min(_S11, _S12 + _S13);
    if(_S15 <= _S14)
    {

#line 166
        return 0.0f;
    }
    float _S16 = (_S15 - _S14) / 8.0f;

#line 168
    float previous_0 = erfApprox_0((_S14 - _S12) * k_0);

#line 168
    int i_0 = int(0);

#line 168
    float sum_0 = 0.0f;


    for(;;)
    {

#line 171
        if(i_0 < int(8))
        {
        }
        else
        {

#line 171
            break;
        }
        float _S17 = float(i_0);

#line 173
        float next_0 = erfApprox_0((_S14 + _S16 * (_S17 + 1.0f) - _S12) * k_0);
        float y_0 = _S14 + _S16 * (_S17 + 0.5f);


        float _S18 = radii_2.w;

        float _S19 = radii_2.y;
        float _S20 = radii_2.z;
        float _S21 = p_1.x;

#line 181
        float sum_1 = sum_0 + (next_0 - previous_0) * (erfApprox_0((_S5 - max(cornerInset_0(_S19, _S19 - _S11 - y_0), cornerInset_0(_S20, y_0 - (_S11 - _S20))) - _S21) * k_0) - erfApprox_0((- _S5 + max(cornerInset_0(_S7, _S7 - _S11 - y_0), cornerInset_0(_S18, y_0 - (_S11 - _S18))) - _S21) * k_0));

#line 171
        int _S22 = i_0 + int(1);

#line 171
        previous_0 = next_0;

#line 171
        i_0 = _S22;

#line 171
        sum_0 = sum_1;

#line 171
    }

#line 184
    return 0.25f * sum_0;
}


#line 192
float sdAnnularSector_0(float2 p_2, float innerRadius_0, float outerRadius_0, float startAngle_0, float endAngle_0, float rounding_0)
{

    float rIn_0 = innerRadius_0 + rounding_0;
    float rOut_0 = outerRadius_0 - rounding_0;
    float mid_0 = (startAngle_0 + endAngle_0) / 2.0f;
    float half_0 = (endAngle_0 - startAngle_0) / 2.0f;

    float cosMid_0 = cos(mid_0);
    float sinMid_0 = sin(mid_0);
    float _S23 = p_2.x;

#line 202
    float _S24 = p_2.y;

#line 202
    float qx_0 = cosMid_0 * _S23 + sinMid_0 * _S24;
    float qy_0 = abs(- sinMid_0 * _S23 + cosMid_0 * _S24);
    float r_2 = sqrt(qx_0 * qx_0 + qy_0 * qy_0);

    float sinHalf_0 = sin(half_0);
    float cosHalf_0 = cos(half_0);
    float w_0 = qx_0 * sinHalf_0 - qy_0 * cosHalf_0;

#line 208
    float d_2;


    if(w_0 >= rounding_0)
    {

#line 211
        d_2 = max(max(rIn_0 - r_2, r_2 - rOut_0), rounding_0 - w_0);

#line 211
    }
    else
    {

#line 218
        float _S25 = rounding_0 * rounding_0;

#line 217
        float s_0 = clamp(qx_0 * cosHalf_0 + qy_0 * sinHalf_0, sqrt(max(rIn_0 * rIn_0 - _S25, 0.0f)), sqrt(max(rOut_0 * rOut_0 - _S25, 0.0f)));

#line 222
        float dx_0 = qx_0 - (s_0 * cosHalf_0 + rounding_0 * sinHalf_0);
        float dy_0 = qy_0 - (s_0 * sinHalf_0 - rounding_0 * cosHalf_0);

#line 223
        d_2 = sqrt(dx_0 * dx_0 + dy_0 * dy_0);

#line 211
    }

#line 226
    return d_2 - rounding_0;
}


#line 87
float stopValue_0(int index_0, int block_0, KernelContext_0 thread* kernelContext_1)
{
    int width_0 = int(kernelContext_1->u_0->colorA_0.x);
    int _S26 = index_0 % width_0;

#line 90
    int _S27 = block_0 * int(kernelContext_1->u_0->colorA_0.y);

#line 90
    int _S28 = index_0 / width_0;

#line 90
    int3 _S29 = int3(_S26, _S27 + _S28, int(0));

#line 90
    return ((kernelContext_1->colorTexture_0).read(vec<uint,2>(((_S29)).xy), uint(((_S29)).z))).x;
}


#line 87
float stopValue_1(int index_1, int block_1, KernelContext_0 thread* kernelContext_2)
{
    int width_1 = int(kernelContext_2->u_0->colorA_0.x);
    int _S30 = index_1 % width_1;

#line 90
    int _S31 = block_1 * int(kernelContext_2->u_0->colorA_0.y);

#line 90
    int _S32 = index_1 / width_1;

#line 90
    int3 _S33 = int3(_S30, _S31 + _S32, int(0));

#line 90
    return ((kernelContext_2->colorTexture_0).read(vec<uint,2>(((_S33)).xy), uint(((_S33)).z))).x;
}

float4 stopColor_0(int index_2, KernelContext_0 thread* kernelContext_3)
{

#line 93
    float _S34 = stopValue_1(index_2, int(1), kernelContext_3);

#line 93
    float _S35 = stopValue_1(index_2, int(2), kernelContext_3);

#line 93
    float _S36 = stopValue_1(index_2, int(3), kernelContext_3);

#line 93
    float _S37 = stopValue_1(index_2, int(4), kernelContext_3);

    return float4(_S34, _S35, _S36, _S37);
}


#line 77
float4 gradientColor_0(float4 from_0, float4 to_0, float t_0, float premultiplied_0)
{
    if(premultiplied_0 < 0.5f)
    {

#line 79
        return mix(from_0, to_0, float4(t_0) );
    }

#line 80
    float _S38 = from_0.w;

#line 80
    float _S39 = to_0.w;

#line 80
    float4 mixed_0 = mix(float4(from_0.xyz * float3(_S38) , _S38), float4(to_0.xyz * float3(_S39) , _S39), float4(t_0) );
    float _S40 = mixed_0.w;

#line 81
    float4 _S41;

#line 81
    if(_S40 > 0.0f)
    {

#line 81
        _S41 = float4(mixed_0.xyz / float3(_S40) , _S40);

#line 81
    }
    else
    {

#line 81
        _S41 = float4(0.0f, 0.0f, 0.0f, 0.0f);

#line 81
    }

#line 81
    return _S41;
}


#line 100
float4 tableColor_0(float t_1, KernelContext_0 thread* kernelContext_4)
{
    int count_0 = int(kernelContext_4->u_0->colorA_0.z);
    if(t_1 != t_1)
    {

#line 103
        float4 _S42 = stopColor_0(count_0 - int(1), kernelContext_4);

#line 103
        return _S42;
    }

#line 103
    int low_0 = int(0);

#line 103
    int high_0 = count_0;


    for(;;)
    {

#line 106
        if(low_0 < high_0)
        {
        }
        else
        {

#line 106
            break;
        }
        int middle_0 = (low_0 + high_0) / int(2);

#line 108
        float _S43 = stopValue_0(middle_0, int(0), kernelContext_4);
        if(_S43 <= t_1)
        {

#line 109
            low_0 = middle_0 + int(1);

#line 109
        }
        else
        {

#line 109
            high_0 = middle_0;

#line 109
        }

#line 106
    }

#line 111
    int at_0 = low_0 - int(1);
    if(at_0 < int(0))
    {

#line 112
        float4 _S44 = stopColor_0(int(0), kernelContext_4);

#line 112
        return _S44;
    }

#line 113
    int _S45 = count_0 - int(1);

#line 113
    if(at_0 == _S45)
    {

#line 113
        float4 _S46 = stopColor_0(_S45, kernelContext_4);

#line 113
        return _S46;
    }

#line 113
    float _S47 = stopValue_0(at_0, int(0), kernelContext_4);

    int _S48 = at_0 + int(1);

#line 115
    float _S49 = stopValue_0(_S48, int(0), kernelContext_4);

#line 115
    float4 _S50 = stopColor_0(at_0, kernelContext_4);

#line 115
    float4 _S51 = stopColor_0(_S48, kernelContext_4);
    return gradientColor_0(_S50, _S51, clamp((t_1 - _S47) / (_S49 - _S47), 0.0f, 1.0f), kernelContext_4->u_0->flags_0.w);
}


#line 116
struct pixelOutput_0
{
    float4 output_1 [[color(0)]];
};


#line 238
[[fragment]] pixelOutput_0 sdf_fragment(float4 position_0 [[position]], DrawUniforms_0 constant* u_2 [[buffer(0)]], texture2d<float, access::sample> colorTexture_2 [[texture(1)]], texture2d<float, access::sample> coverageTexture_2 [[texture(0)]], sampler textureSampler_2 [[sampler(0)]])
{

#line 238
    thread KernelContext_0 kernelContext_5;

#line 238
    (&kernelContext_5)->u_0 = u_2;

#line 238
    (&kernelContext_5)->colorTexture_0 = colorTexture_2;

#line 238
    (&kernelContext_5)->coverageTexture_0 = coverageTexture_2;

#line 238
    (&kernelContext_5)->textureSampler_0 = textureSampler_2;


    float2 pixel_0 = position_0.xy;

    float _S52 = pixel_0.x;

#line 243
    float _S53 = pixel_0.y;

#line 243
    float _S54 = _S52 * u_2->inv0_0.x + _S53 * u_2->inv0_0.y + u_2->inv0_0.z;
    float _S55 = _S52 * u_2->inv1_0.x + _S53 * u_2->inv1_0.y + u_2->inv1_0.z;

#line 242
    float2 local_0 = float2(_S54, _S55);

#line 242
    bool _S56;

#line 248
    if((u_2->flags_0.x) > 1.5f)
    {

#line 248
        if((u_2->flags_0.x) < 2.5f)
        {

#line 248
            _S56 = true;

#line 248
        }
        else
        {

#line 248
            _S56 = (u_2->flags_0.x) > 3.5f;

#line 248
        }

#line 248
    }
    else
    {

#line 248
        _S56 = false;

#line 248
    }

#line 248
    float coverage_0;

#line 248
    float dx_1;

#line 248
    if(_S56)
    {

        float inside_0 = clamp(0.5f - sdRoundedRect_0(local_0 - (&kernelContext_5)->u_0->colorB_0.xy, (&kernelContext_5)->u_0->colorB_0.zw, (&kernelContext_5)->u_0->gradient_0) * u_2->inv0_0.w, 0.0f, 1.0f);
        bool inner_0 = (u_2->flags_0.x) > 3.5f;

        if(inner_0)
        {

#line 254
            coverage_0 = inside_0;

#line 254
        }
        else
        {

#line 254
            if(inside_0 >= 1.0f)
            {

#line 254
                coverage_0 = 0.0f;

#line 254
            }
            else
            {

#line 254
                coverage_0 = (1.0f - inside_0) / (1.0f - inside_0 * u_2->flags_0.w);

#line 254
            }

#line 254
        }
        if(coverage_0 <= 0.0f)
        {

#line 255
            discard_fragment();

#line 255
        }
        float shadow_0 = shadowCoverage_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->rect_0.zw, (&kernelContext_5)->u_0->radii_0, u_2->inv1_0.w, u_2->inv0_0.w);
        if(inner_0)
        {

#line 257
            dx_1 = 1.0f - shadow_0;

#line 257
        }
        else
        {

#line 257
            dx_1 = shadow_0;

#line 257
        }

#line 257
        coverage_0 = dx_1 * coverage_0;

#line 248
    }
    else
    {

#line 262
        if((u_2->flags_0.x) > 2.5f)
        {

#line 262
            coverage_0 = sdAnnularSector_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->radii_0.x, (&kernelContext_5)->u_0->rect_0.z, (&kernelContext_5)->u_0->radii_0.y, (&kernelContext_5)->u_0->radii_0.z, (&kernelContext_5)->u_0->radii_0.w);

#line 262
        }
        else
        {



            float d_3 = sdRoundedRect_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->rect_0.zw, (&kernelContext_5)->u_0->radii_0);
            if((u_2->flags_0.x) > 0.5f)
            {

#line 269
                _S56 = (u_2->flags_0.x) < 1.5f;

#line 269
            }
            else
            {

#line 269
                _S56 = false;

#line 269
            }

#line 269
            if(_S56)
            {

#line 269
                coverage_0 = abs(d_3) - u_2->inv1_0.w / 2.0f;

#line 269
            }
            else
            {

#line 269
                coverage_0 = d_3;

#line 269
            }

#line 262
        }

#line 262
        coverage_0 = clamp(0.5f - coverage_0 * u_2->inv0_0.w, 0.0f, 1.0f);

#line 248
    }

#line 274
    if(coverage_0 <= 0.0f)
    {

#line 274
        discard_fragment();

#line 274
    }



    if((u_2->flags_0.z) > 0.5f)
    {

        float coverage_1 = coverage_0 * clamp(0.5f - sdRoundedRect_0(pixel_0 - (&kernelContext_5)->u_0->clipRect_0.xy, (&kernelContext_5)->u_0->clipRect_0.zw, (&kernelContext_5)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_1 <= 0.0f)
        {

#line 282
            discard_fragment();

#line 282
        }

#line 282
        coverage_0 = coverage_1;

#line 278
    }

#line 288
    float4 _S57 = (&kernelContext_5)->u_0->colorA_0;

#line 288
    float dy_1;

#line 288
    float4 srgb_0;
    if((u_2->flags_0.y) > 3.5f)
    {
        if(((&kernelContext_5)->u_0->gradient_0.z) <= 0.0f)
        {

#line 291
            dx_1 = 0.0f;

#line 291
        }
        else
        {

#line 291
            dx_1 = (_S54 - (&kernelContext_5)->u_0->gradient_0.x) / (&kernelContext_5)->u_0->gradient_0.z;

#line 291
        }
        if(((&kernelContext_5)->u_0->gradient_0.w) <= 0.0f)
        {

#line 292
            dy_1 = 0.0f;

#line 292
        }
        else
        {

#line 292
            dy_1 = (_S55 - (&kernelContext_5)->u_0->gradient_0.y) / (&kernelContext_5)->u_0->gradient_0.w;

#line 292
        }

#line 292
        float4 _S58 = tableColor_0(sqrt(dx_1 * dx_1 + dy_1 * dy_1), &kernelContext_5);

#line 292
        srgb_0 = _S58;

#line 289
    }
    else
    {



        if((u_2->flags_0.y) > 2.5f)
        {
            float2 axis_0 = (&kernelContext_5)->u_0->gradient_0.zw - (&kernelContext_5)->u_0->gradient_0.xy;
            float len2_0 = dot(axis_0, axis_0);
            if(len2_0 <= 0.0f)
            {

#line 299
                dx_1 = 0.0f;

#line 299
            }
            else
            {

#line 299
                dx_1 = dot(local_0 - (&kernelContext_5)->u_0->gradient_0.xy, axis_0) / len2_0;

#line 299
            }

#line 299
            float4 _S59 = tableColor_0(dx_1, &kernelContext_5);

#line 299
            srgb_0 = _S59;

#line 295
        }
        else
        {



            if((u_2->flags_0.y) > 1.5f)
            {

                if(((&kernelContext_5)->u_0->gradient_0.z) <= 0.0f)
                {

#line 304
                    dx_1 = 0.0f;

#line 304
                }
                else
                {

#line 304
                    dx_1 = (_S54 - (&kernelContext_5)->u_0->gradient_0.x) / (&kernelContext_5)->u_0->gradient_0.z;

#line 304
                }
                if(((&kernelContext_5)->u_0->gradient_0.w) <= 0.0f)
                {

#line 305
                    dy_1 = 0.0f;

#line 305
                }
                else
                {

#line 305
                    dy_1 = (_S55 - (&kernelContext_5)->u_0->gradient_0.y) / (&kernelContext_5)->u_0->gradient_0.w;

#line 305
                }

#line 305
                srgb_0 = gradientColor_0((&kernelContext_5)->u_0->colorA_0, (&kernelContext_5)->u_0->colorB_0, clamp(sqrt(dx_1 * dx_1 + dy_1 * dy_1), 0.0f, 1.0f), u_2->flags_0.w);

#line 301
            }
            else
            {

#line 309
                if((u_2->flags_0.y) > 0.5f)
                {
                    float2 axis_1 = (&kernelContext_5)->u_0->gradient_0.zw - (&kernelContext_5)->u_0->gradient_0.xy;
                    float len2_1 = dot(axis_1, axis_1);
                    if(len2_1 <= 0.0f)
                    {

#line 313
                        dx_1 = 0.0f;

#line 313
                    }
                    else
                    {

#line 313
                        dx_1 = clamp(dot(local_0 - (&kernelContext_5)->u_0->gradient_0.xy, axis_1) / len2_1, 0.0f, 1.0f);

#line 313
                    }

#line 313
                    srgb_0 = gradientColor_0((&kernelContext_5)->u_0->colorA_0, (&kernelContext_5)->u_0->colorB_0, dx_1, u_2->flags_0.w);

#line 309
                }
                else
                {

#line 309
                    srgb_0 = _S57;

#line 309
                }

#line 301
            }

#line 295
        }

#line 289
    }

#line 319
    float a_1 = srgb_0.w * coverage_0;

#line 319
    pixelOutput_0 _S60 = { float4(srgb_0.xyz * float3(a_1) , a_1) };
    return _S60;
}


#line 53
float srgbToLinear_0(float c_0)
{
    float _S61 = clamp(c_0, 0.0f, 1.0f);

#line 55
    float _S62;
    if(_S61 <= 0.04044999927282333f)
    {

#line 56
        _S62 = _S61 / 12.92000007629394531f;

#line 56
    }
    else
    {

#line 56
        _S62 = pow((_S61 + 0.05499999970197678f) / 1.0549999475479126f, 2.40000009536743164f);

#line 56
    }

#line 56
    return _S62;
}


#line 41
float linearToSrgb_0(float c_1)
{
    float _S63 = clamp(c_1, 0.0f, 1.0f);

#line 43
    float _S64;
    if(_S63 <= 0.00313080009073019f)
    {

#line 44
        _S64 = _S63 * 12.92000007629394531f;

#line 44
    }
    else
    {

#line 44
        _S64 = 1.0549999475479126f * pow(_S63, 0.4166666567325592f) - 0.05499999970197678f;

#line 44
    }

#line 44
    return _S64;
}


#line 64
float glyphCoverage_0(float coverage_2, float3 srgb_1)
{
    float src_0 = linearToSrgb_0(srgbToLinear_0(srgb_1.x) * 0.2125999927520752f + srgbToLinear_0(srgb_1.y) * 0.71520000696182251f + srgbToLinear_0(srgb_1.z) * 0.07220000028610229f);

    float dst_0 = 1.0f - src_0;
    float _S65 = src_0 - dst_0;

#line 69
    if((abs(_S65)) < 0.00390625f)
    {

#line 69
        return coverage_2;
    }
    return clamp((linearToSrgb_0(srgbToLinear_0(src_0) * coverage_2 + srgbToLinear_0(dst_0) * (1.0f - coverage_2)) - dst_0) / _S65, 0.0f, 1.0f);
}


#line 71
struct pixelOutput_1
{
    float4 output_2 [[color(0)]];
};


#line 327
[[fragment]] pixelOutput_1 textured_fragment(float4 position_1 [[position]], DrawUniforms_0 constant* u_3 [[buffer(0)]], texture2d<float, access::sample> colorTexture_3 [[texture(1)]], texture2d<float, access::sample> coverageTexture_3 [[texture(0)]], sampler textureSampler_3 [[sampler(0)]])
{

#line 327
    thread KernelContext_0 kernelContext_6;

#line 327
    (&kernelContext_6)->u_0 = u_3;

#line 327
    (&kernelContext_6)->colorTexture_0 = colorTexture_3;

#line 327
    (&kernelContext_6)->coverageTexture_0 = coverageTexture_3;

#line 327
    (&kernelContext_6)->textureSampler_0 = textureSampler_3;

    float2 pixel_1 = position_1.xy;

    float _S66 = pixel_1.x;

#line 331
    float _S67 = pixel_1.y;

#line 331
    float _S68 = _S66 * u_3->inv0_0.x + _S67 * u_3->inv0_0.y + u_3->inv0_0.z;
    float _S69 = _S66 * u_3->inv1_0.x + _S67 * u_3->inv1_0.y + u_3->inv1_0.z;

#line 330
    float2 local_1 = float2(_S68, _S69);

#line 336
    float2 uv_0 = (local_1 - (u_3->rect_0.xy - u_3->rect_0.zw)) / (u_3->rect_0.zw * float2(2.0f) );
    float _S70 = uv_0.x;

#line 337
    bool _S71;

#line 337
    if(_S70 < 0.0f)
    {

#line 337
        _S71 = true;

#line 337
    }
    else
    {

#line 337
        _S71 = _S70 >= 1.0f;

#line 337
    }

#line 337
    if(_S71)
    {

#line 337
        _S71 = true;

#line 337
    }
    else
    {

#line 337
        _S71 = (uv_0.y) < 0.0f;

#line 337
    }

#line 337
    if(_S71)
    {

#line 337
        _S71 = true;

#line 337
    }
    else
    {

#line 337
        _S71 = (uv_0.y) >= 1.0f;

#line 337
    }

#line 337
    if(_S71)
    {

#line 337
        discard_fragment();

#line 337
    }



    int3 _S72 = int3(min(int((&kernelContext_6)->u_0->gradient_0.x) - int(1), int(_S70 * (&kernelContext_6)->u_0->gradient_0.x)), min(int((&kernelContext_6)->u_0->gradient_0.y) - int(1), int(uv_0.y * (&kernelContext_6)->u_0->gradient_0.y)), int(0));

#line 341
    float coverage_3 = (((&kernelContext_6)->coverageTexture_0).read(vec<uint,2>(((_S72)).xy), uint(((_S72)).z)).x);
    if(coverage_3 <= 0.0f)
    {

#line 342
        discard_fragment();

#line 342
    }

#line 349
    float4 _S73 = (&kernelContext_6)->u_0->colorA_0;

#line 349
    float coverage_4;

#line 349
    float dy_2;

#line 349
    float4 srgb_2;
    if(((&kernelContext_6)->u_0->flags_0.y) > 3.5f)
    {
        if(((&kernelContext_6)->u_0->radii_0.z) <= 0.0f)
        {

#line 352
            coverage_4 = 0.0f;

#line 352
        }
        else
        {

#line 352
            coverage_4 = (_S68 - (&kernelContext_6)->u_0->radii_0.x) / (&kernelContext_6)->u_0->radii_0.z;

#line 352
        }
        if(((&kernelContext_6)->u_0->radii_0.w) <= 0.0f)
        {

#line 353
            dy_2 = 0.0f;

#line 353
        }
        else
        {

#line 353
            dy_2 = (_S69 - (&kernelContext_6)->u_0->radii_0.y) / (&kernelContext_6)->u_0->radii_0.w;

#line 353
        }

#line 353
        float4 _S74 = tableColor_0(sqrt(coverage_4 * coverage_4 + dy_2 * dy_2), &kernelContext_6);

#line 353
        srgb_2 = _S74;

#line 350
    }
    else
    {



        if(((&kernelContext_6)->u_0->flags_0.y) > 2.5f)
        {
            float2 axis_2 = (&kernelContext_6)->u_0->radii_0.zw - (&kernelContext_6)->u_0->radii_0.xy;
            float len2_2 = dot(axis_2, axis_2);
            if(len2_2 <= 0.0f)
            {

#line 360
                coverage_4 = 0.0f;

#line 360
            }
            else
            {

#line 360
                coverage_4 = dot(local_1 - (&kernelContext_6)->u_0->radii_0.xy, axis_2) / len2_2;

#line 360
            }

#line 360
            float4 _S75 = tableColor_0(coverage_4, &kernelContext_6);

#line 360
            srgb_2 = _S75;

#line 356
        }
        else
        {



            if(((&kernelContext_6)->u_0->flags_0.y) > 1.5f)
            {

                if(((&kernelContext_6)->u_0->radii_0.z) <= 0.0f)
                {

#line 365
                    coverage_4 = 0.0f;

#line 365
                }
                else
                {

#line 365
                    coverage_4 = (_S68 - (&kernelContext_6)->u_0->radii_0.x) / (&kernelContext_6)->u_0->radii_0.z;

#line 365
                }
                if(((&kernelContext_6)->u_0->radii_0.w) <= 0.0f)
                {

#line 366
                    dy_2 = 0.0f;

#line 366
                }
                else
                {

#line 366
                    dy_2 = (_S69 - (&kernelContext_6)->u_0->radii_0.y) / (&kernelContext_6)->u_0->radii_0.w;

#line 366
                }

#line 366
                srgb_2 = gradientColor_0((&kernelContext_6)->u_0->colorA_0, (&kernelContext_6)->u_0->colorB_0, clamp(sqrt(coverage_4 * coverage_4 + dy_2 * dy_2), 0.0f, 1.0f), (&kernelContext_6)->u_0->flags_0.w);

#line 362
            }
            else
            {

#line 370
                if(((&kernelContext_6)->u_0->flags_0.y) > 0.5f)
                {
                    float2 axis_3 = (&kernelContext_6)->u_0->radii_0.zw - (&kernelContext_6)->u_0->radii_0.xy;
                    float len2_3 = dot(axis_3, axis_3);
                    if(len2_3 <= 0.0f)
                    {

#line 374
                        coverage_4 = 0.0f;

#line 374
                    }
                    else
                    {

#line 374
                        coverage_4 = clamp(dot(local_1 - (&kernelContext_6)->u_0->radii_0.xy, axis_3) / len2_3, 0.0f, 1.0f);

#line 374
                    }

#line 374
                    srgb_2 = gradientColor_0((&kernelContext_6)->u_0->colorA_0, (&kernelContext_6)->u_0->colorB_0, coverage_4, (&kernelContext_6)->u_0->flags_0.w);

#line 370
                }
                else
                {

#line 370
                    srgb_2 = _S73;

#line 370
                }

#line 362
            }

#line 356
        }

#line 350
    }

#line 380
    if(((&kernelContext_6)->u_0->flags_0.x) > 0.5f)
    {

#line 380
        coverage_4 = glyphCoverage_0(coverage_3, srgb_2.xyz);

#line 380
    }
    else
    {

#line 380
        coverage_4 = coverage_3;

#line 380
    }

    if(((&kernelContext_6)->u_0->flags_0.z) > 0.5f)
    {

        float coverage_5 = coverage_4 * clamp(0.5f - sdRoundedRect_0(pixel_1 - (&kernelContext_6)->u_0->clipRect_0.xy, (&kernelContext_6)->u_0->clipRect_0.zw, (&kernelContext_6)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_5 <= 0.0f)
        {

#line 386
            discard_fragment();

#line 386
        }

#line 386
        coverage_4 = coverage_5;

#line 382
    }

#line 389
    float a_2 = srgb_2.w * coverage_4;

#line 389
    pixelOutput_1 _S76 = { float4(srgb_2.xyz * float3(a_2) , a_2) };
    return _S76;
}


#line 390
struct pixelOutput_2
{
    float4 output_3 [[color(0)]];
};


#line 400
[[fragment]] pixelOutput_2 blur_down(float4 position_2 [[position]], DrawUniforms_0 constant* u_4 [[buffer(0)]], texture2d<float, access::sample> colorTexture_4 [[texture(1)]], texture2d<float, access::sample> coverageTexture_4 [[texture(0)]], sampler textureSampler_4 [[sampler(0)]])
{

#line 400
    thread KernelContext_0 kernelContext_7;

#line 400
    (&kernelContext_7)->u_0 = u_4;

#line 400
    (&kernelContext_7)->colorTexture_0 = colorTexture_4;

#line 400
    (&kernelContext_7)->coverageTexture_0 = coverageTexture_4;

#line 400
    (&kernelContext_7)->textureSampler_0 = textureSampler_4;

    float2 uv_1 = position_2.xy / (u_4->rect_0.zw * float2(2.0f) );
    float2 half_1 = u_4->gradient_0.xy;

#line 408
    float2 _S77 = float2(half_1.x, - half_1.y);

#line 408
    pixelOutput_2 _S78 = { (((colorTexture_4).sample((textureSampler_4), (uv_1))) * float4(4.0f)  + ((colorTexture_4).sample((textureSampler_4), (uv_1 - half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + _S77))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 - _S77)))) / float4(8.0f)  };

    return _S78;
}


#line 410
struct pixelOutput_3
{
    float4 output_4 [[color(0)]];
};


#line 414
[[fragment]] pixelOutput_3 blur_up(float4 position_3 [[position]], DrawUniforms_0 constant* u_5 [[buffer(0)]], texture2d<float, access::sample> colorTexture_5 [[texture(1)]], texture2d<float, access::sample> coverageTexture_5 [[texture(0)]], sampler textureSampler_5 [[sampler(0)]])
{

#line 414
    thread KernelContext_0 kernelContext_8;

#line 414
    (&kernelContext_8)->u_0 = u_5;

#line 414
    (&kernelContext_8)->colorTexture_0 = colorTexture_5;

#line 414
    (&kernelContext_8)->coverageTexture_0 = coverageTexture_5;

#line 414
    (&kernelContext_8)->textureSampler_0 = textureSampler_5;

    float2 uv_2 = position_3.xy / (u_5->rect_0.zw * float2(2.0f) );
    float2 half_2 = u_5->gradient_0.xy;

    float _S79 = half_2.x;

#line 419
    float _S80 = - _S79;
    float _S81 = half_2.y;

#line 420
    float4 _S82 = float4(2.0f) ;



    float _S83 = - _S81;

#line 424
    pixelOutput_3 _S84 = { (((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S80 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S80, _S81)))) * _S82 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S81 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S79, _S81)))) * _S82 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S79 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S79, _S83)))) * _S82 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S83 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S80, _S83)))) * _S82) / float4(12.0f)  };


    return _S84;
}


#line 427
struct pixelOutput_4
{
    float4 output_5 [[color(0)]];
};


#line 437
[[fragment]] pixelOutput_4 layer_composite(float4 position_4 [[position]], DrawUniforms_0 constant* u_6 [[buffer(0)]], texture2d<float, access::sample> colorTexture_6 [[texture(1)]], texture2d<float, access::sample> coverageTexture_6 [[texture(0)]], sampler textureSampler_6 [[sampler(0)]])
{

#line 437
    thread KernelContext_0 kernelContext_9;

#line 437
    (&kernelContext_9)->u_0 = u_6;

#line 437
    (&kernelContext_9)->colorTexture_0 = colorTexture_6;

#line 437
    (&kernelContext_9)->coverageTexture_0 = coverageTexture_6;

#line 437
    (&kernelContext_9)->textureSampler_0 = textureSampler_6;

    float2 pixel_2 = position_4.xy;

    float _S85 = pixel_2.x;

#line 441
    float _S86 = pixel_2.y;



    float2 uv_3 = (float2(_S85 * u_6->inv0_0.x + _S86 * u_6->inv0_0.y + u_6->inv0_0.z, _S85 * u_6->inv1_0.x + _S86 * u_6->inv1_0.y + u_6->inv1_0.z) - (u_6->rect_0.xy - u_6->rect_0.zw)) / (u_6->rect_0.zw * float2(2.0f) );
    float _S87 = uv_3.x;

#line 446
    bool _S88;

#line 446
    if(_S87 < 0.0f)
    {

#line 446
        _S88 = true;

#line 446
    }
    else
    {

#line 446
        _S88 = _S87 >= 1.0f;

#line 446
    }

#line 446
    if(_S88)
    {

#line 446
        _S88 = true;

#line 446
    }
    else
    {

#line 446
        _S88 = (uv_3.y) < 0.0f;

#line 446
    }

#line 446
    if(_S88)
    {

#line 446
        _S88 = true;

#line 446
    }
    else
    {

#line 446
        _S88 = (uv_3.y) >= 1.0f;

#line 446
    }

#line 446
    if(_S88)
    {

#line 446
        discard_fragment();

#line 446
    }



    int3 _S89 = int3(min(int((&kernelContext_9)->u_0->gradient_0.x) - int(1), int(_S87 * (&kernelContext_9)->u_0->gradient_0.x)), min(int((&kernelContext_9)->u_0->gradient_0.y) - int(1), int(uv_3.y * (&kernelContext_9)->u_0->gradient_0.y)), int(0));

#line 450
    float4 texel_0 = (((&kernelContext_9)->colorTexture_0).read(vec<uint,2>(((_S89)).xy), uint(((_S89)).z)));

    float alpha_0 = (&kernelContext_9)->u_0->colorA_0.w;

#line 452
    float alpha_1;
    if(((&kernelContext_9)->u_0->flags_0.z) > 0.5f)
    {

#line 453
        alpha_1 = alpha_0 * clamp(0.5f - sdRoundedRect_0(pixel_2 - (&kernelContext_9)->u_0->clipRect_0.xy, (&kernelContext_9)->u_0->clipRect_0.zw, (&kernelContext_9)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 453
    }
    else
    {

#line 453
        alpha_1 = alpha_0;

#line 453
    }

#line 458
    if(alpha_1 <= 0.0f)
    {

#line 458
        discard_fragment();

#line 458
    }

#line 458
    pixelOutput_4 _S90 = { texel_0 * float4(alpha_1)  };

    return _S90;
}


#line 47
float3 linearToSrgb3_0(float3 c_2)
{
    return float3(linearToSrgb_0(c_2.x), linearToSrgb_0(c_2.y), linearToSrgb_0(c_2.z));
}


#line 49
struct pixelOutput_5
{
    float4 output_6 [[color(0)]];
};


#line 468
[[fragment]] pixelOutput_5 textured_rgba_fragment(float4 position_5 [[position]], DrawUniforms_0 constant* u_7 [[buffer(0)]], texture2d<float, access::sample> colorTexture_7 [[texture(1)]], texture2d<float, access::sample> coverageTexture_7 [[texture(0)]], sampler textureSampler_7 [[sampler(0)]])
{

#line 468
    thread KernelContext_0 kernelContext_10;

#line 468
    (&kernelContext_10)->u_0 = u_7;

#line 468
    (&kernelContext_10)->colorTexture_0 = colorTexture_7;

#line 468
    (&kernelContext_10)->coverageTexture_0 = coverageTexture_7;

#line 468
    (&kernelContext_10)->textureSampler_0 = textureSampler_7;

    float2 pixel_3 = position_5.xy;

    float _S91 = pixel_3.x;

#line 472
    float _S92 = pixel_3.y;



    float2 uv_4 = (float2(_S91 * u_7->inv0_0.x + _S92 * u_7->inv0_0.y + u_7->inv0_0.z, _S91 * u_7->inv1_0.x + _S92 * u_7->inv1_0.y + u_7->inv1_0.z) - (u_7->rect_0.xy - u_7->rect_0.zw)) / (u_7->rect_0.zw * float2(2.0f) );
    float _S93 = uv_4.x;

#line 477
    bool _S94;

#line 477
    if(_S93 < 0.0f)
    {

#line 477
        _S94 = true;

#line 477
    }
    else
    {

#line 477
        _S94 = _S93 >= 1.0f;

#line 477
    }

#line 477
    if(_S94)
    {

#line 477
        _S94 = true;

#line 477
    }
    else
    {

#line 477
        _S94 = (uv_4.y) < 0.0f;

#line 477
    }

#line 477
    if(_S94)
    {

#line 477
        _S94 = true;

#line 477
    }
    else
    {

#line 477
        _S94 = (uv_4.y) >= 1.0f;

#line 477
    }

#line 477
    if(_S94)
    {

#line 477
        discard_fragment();

#line 477
    }



    int3 _S95 = int3(min(int((&kernelContext_10)->u_0->gradient_0.x) - int(1), int(_S93 * (&kernelContext_10)->u_0->gradient_0.x)), min(int((&kernelContext_10)->u_0->gradient_0.y) - int(1), int(uv_4.y * (&kernelContext_10)->u_0->gradient_0.y)), int(0));

#line 481
    float4 texel_1 = (((&kernelContext_10)->colorTexture_0).read(vec<uint,2>(((_S95)).xy), uint(((_S95)).z)));

#line 481
    float coverage_6;


    if(((&kernelContext_10)->u_0->flags_0.z) > 0.5f)
    {

#line 484
        coverage_6 = clamp(0.5f - sdRoundedRect_0(pixel_3 - (&kernelContext_10)->u_0->clipRect_0.xy, (&kernelContext_10)->u_0->clipRect_0.zw, (&kernelContext_10)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 484
    }
    else
    {

#line 484
        coverage_6 = 1.0f;

#line 484
    }

#line 490
    float a_3 = texel_1.w * coverage_6;
    if(a_3 <= 0.0f)
    {

#line 491
        discard_fragment();

#line 491
    }

#line 491
    pixelOutput_5 _S96 = { float4(linearToSrgb3_0(texel_1.xyz) * float3(a_3) , a_3) };
    return _S96;
}


#line 499
float tileTexel_0(float offset_0, float period_0, float extent_0, float repeats_0, float size_0)
{

#line 499
    bool _S97;

    if(!(period_0 > 0.0f))
    {

#line 501
        _S97 = true;

#line 501
    }
    else
    {

#line 501
        _S97 = !(extent_0 > 0.0f);

#line 501
    }

#line 501
    if(_S97)
    {

#line 501
        _S97 = true;

#line 501
    }
    else
    {

#line 501
        _S97 = size_0 <= 0.0f;

#line 501
    }

#line 501
    if(_S97)
    {

#line 501
        return -1.0f;
    }

#line 502
    float cell_0 = floor(offset_0 / period_0);
    float within_0 = offset_0 - cell_0 * period_0;

#line 503
    float cell_1;

#line 503
    float within_1;


    if(within_0 < 0.0f)
    {

#line 506
        float within_2 = within_0 + period_0;

#line 506
        cell_1 = cell_0 - 1.0f;

#line 506
        within_1 = within_2;

#line 506
    }
    else
    {

#line 507
        if(within_0 >= period_0)
        {

#line 507
            float within_3 = within_0 - period_0;

#line 507
            cell_1 = cell_0 + 1.0f;

#line 507
            within_1 = within_3;

#line 507
        }
        else
        {

#line 507
            cell_1 = cell_0;

#line 507
            within_1 = within_0;

#line 507
        }

#line 506
    }

    if(repeats_0 < 0.5f)
    {

#line 508
        _S97 = cell_1 != 0.0f;

#line 508
    }
    else
    {

#line 508
        _S97 = false;

#line 508
    }

#line 508
    if(_S97)
    {

#line 508
        return -1.0f;
    }

#line 509
    if(within_1 >= extent_0)
    {

#line 509
        _S97 = extent_0 < period_0;

#line 509
    }
    else
    {

#line 509
        _S97 = false;

#line 509
    }

#line 509
    if(_S97)
    {

#line 509
        return -1.0f;
    }

#line 510
    return min(within_1 / extent_0, 1.0f) * size_0;
}


#line 519
int tileIndex_0(int index_3, int size_1, float wraps_0)
{
    if(wraps_0 < 0.5f)
    {

#line 521
        return clamp(index_3, int(0), size_1 - int(1));
    }

#line 521
    int _S98;
    if(index_3 < int(0))
    {

#line 522
        int _S99 = size_1 - int(1);

#line 522
        int _S100 = (int(-1) - index_3) % size_1;

#line 522
        _S98 = _S99 - _S100;

#line 522
    }
    else
    {

#line 522
        int _S101 = index_3 % size_1;

#line 522
        _S98 = _S101;

#line 522
    }

#line 522
    return _S98;
}


float4 tileTexelPremultiplied_0(int x_1, int y_1, KernelContext_0 thread* kernelContext_11)
{
    int3 _S102 = int3(x_1, y_1, int(0));

#line 528
    float4 texel_2 = ((kernelContext_11->colorTexture_0).read(vec<uint,2>(((_S102)).xy), uint(((_S102)).z)));
    float _S103 = texel_2.w;

#line 529
    return float4(texel_2.xyz * float3(_S103) , _S103);
}


#line 529
struct pixelOutput_6
{
    float4 output_7 [[color(0)]];
};


#line 541
[[fragment]] pixelOutput_6 tiled_rgba_fragment(float4 position_6 [[position]], DrawUniforms_0 constant* u_8 [[buffer(0)]], texture2d<float, access::sample> colorTexture_8 [[texture(1)]], texture2d<float, access::sample> coverageTexture_8 [[texture(0)]], sampler textureSampler_8 [[sampler(0)]])
{

#line 541
    thread KernelContext_0 kernelContext_12;

#line 541
    (&kernelContext_12)->u_0 = u_8;

#line 541
    (&kernelContext_12)->colorTexture_0 = colorTexture_8;

#line 541
    (&kernelContext_12)->coverageTexture_0 = coverageTexture_8;

#line 541
    (&kernelContext_12)->textureSampler_0 = textureSampler_8;

    float2 pixel_4 = position_6.xy;

    float _S104 = pixel_4.x;

#line 545
    float _S105 = pixel_4.y;

#line 545
    float _S106 = _S104 * u_8->inv0_0.x + _S105 * u_8->inv0_0.y + u_8->inv0_0.z;
    float _S107 = _S104 * u_8->inv1_0.x + _S105 * u_8->inv1_0.y + u_8->inv1_0.z;



    float2 inside_1 = (float2(_S106, _S107) - (u_8->rect_0.xy - u_8->rect_0.zw)) / (u_8->rect_0.zw * float2(2.0f) );
    float _S108 = inside_1.x;

#line 551
    bool _S109;

#line 551
    if(_S108 < 0.0f)
    {

#line 551
        _S109 = true;

#line 551
    }
    else
    {

#line 551
        _S109 = _S108 >= 1.0f;

#line 551
    }

#line 551
    if(_S109)
    {

#line 551
        _S109 = true;

#line 551
    }
    else
    {

#line 551
        _S109 = (inside_1.y) < 0.0f;

#line 551
    }

#line 551
    if(_S109)
    {

#line 551
        _S109 = true;

#line 551
    }
    else
    {

#line 551
        _S109 = (inside_1.y) >= 1.0f;

#line 551
    }

#line 551
    if(_S109)
    {

#line 551
        discard_fragment();

#line 551
    }

    float x_2 = tileTexel_0(_S106 - (&kernelContext_12)->u_0->radii_0.x, (&kernelContext_12)->u_0->radii_0.z, (&kernelContext_12)->u_0->colorA_0.x, (&kernelContext_12)->u_0->colorB_0.x, (&kernelContext_12)->u_0->gradient_0.x);
    if(x_2 < 0.0f)
    {

#line 554
        discard_fragment();

#line 554
    }
    float y_2 = tileTexel_0(_S107 - (&kernelContext_12)->u_0->radii_0.y, (&kernelContext_12)->u_0->radii_0.w, (&kernelContext_12)->u_0->colorA_0.y, (&kernelContext_12)->u_0->colorB_0.y, (&kernelContext_12)->u_0->gradient_0.y);
    if(y_2 < 0.0f)
    {

#line 556
        discard_fragment();

#line 556
    }

    int width_2 = int((&kernelContext_12)->u_0->gradient_0.x);
    int height_0 = int((&kernelContext_12)->u_0->gradient_0.y);
    float fx_0 = x_2 - 0.5f;
    float fy_0 = y_2 - 0.5f;
    float x0_0 = floor(fx_0);
    float y0_0 = floor(fy_0);
    float ax_0 = fx_0 - x0_0;
    float ay_0 = fy_0 - y0_0;
    int _S110 = int(x0_0);

#line 566
    int left_0 = tileIndex_0(_S110, width_2, (&kernelContext_12)->u_0->colorB_0.z);
    int right_0 = tileIndex_0(_S110 + int(1), width_2, (&kernelContext_12)->u_0->colorB_0.z);
    int _S111 = int(y0_0);

#line 568
    int top_0 = tileIndex_0(_S111, height_0, (&kernelContext_12)->u_0->colorB_0.w);
    int bottom_0 = tileIndex_0(_S111 + int(1), height_0, (&kernelContext_12)->u_0->colorB_0.w);

#line 569
    float4 _S112 = tileTexelPremultiplied_0(left_0, top_0, &kernelContext_12);

#line 569
    float4 _S113 = tileTexelPremultiplied_0(right_0, top_0, &kernelContext_12);
    float4 _S114 = float4(ax_0) ;

#line 570
    float4 above_0 = mix(_S112, _S113, _S114);

#line 570
    float4 _S115 = tileTexelPremultiplied_0(left_0, bottom_0, &kernelContext_12);

#line 570
    float4 _S116 = tileTexelPremultiplied_0(right_0, bottom_0, &kernelContext_12);

    float4 filtered_0 = mix(above_0, mix(_S115, _S116, _S114), float4(ay_0) );

    float coverage_7 = (&kernelContext_12)->u_0->colorA_0.w;

#line 574
    float coverage_8;
    if(((&kernelContext_12)->u_0->flags_0.z) > 0.5f)
    {

#line 575
        coverage_8 = coverage_7 * clamp(0.5f - sdRoundedRect_0(pixel_4 - (&kernelContext_12)->u_0->clipRect_0.xy, (&kernelContext_12)->u_0->clipRect_0.zw, (&kernelContext_12)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 575
    }
    else
    {

#line 575
        coverage_8 = coverage_7;

#line 575
    }

#line 581
    float _S117 = filtered_0.w;

#line 581
    if(_S117 <= 0.0f)
    {

#line 581
        discard_fragment();

#line 581
    }

#line 581
    float3 _S118 = float3(_S117) ;


    float4 result_0 = float4(linearToSrgb3_0(filtered_0.xyz / _S118) * _S118, _S117) * float4(coverage_8) ;
    if((result_0.w) <= 0.0f)
    {

#line 585
        discard_fragment();

#line 585
    }

#line 585
    pixelOutput_6 _S119 = { result_0 };
    return _S119;
}


#line 598
float maskParameter_0(float2 local_2, KernelContext_0 thread* kernelContext_13)
{

#line 598
    float dx_2;

    if((kernelContext_13->u_0->flags_0.y) > 1.5f)
    {
        float2 offset_1 = local_2 - kernelContext_13->u_0->gradient_0.xy;

#line 602
        bool beyond_0;



        if((kernelContext_13->u_0->gradient_0.z) > 0.0f)
        {

#line 606
            float _S120 = clamp(offset_1.x / kernelContext_13->u_0->gradient_0.z, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 606
            beyond_0 = false;

#line 606
            dx_2 = _S120;

#line 606
        }
        else
        {

#line 606
            beyond_0 = (offset_1.x) != 0.0f;

#line 606
            dx_2 = 0.0f;

#line 606
        }

#line 606
        float dy_3;
        if((kernelContext_13->u_0->gradient_0.w) > 0.0f)
        {

#line 607
            dy_3 = clamp(offset_1.y / kernelContext_13->u_0->gradient_0.w, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 607
        }
        else
        {

#line 607
            if((offset_1.y) != 0.0f)
            {

#line 607
                beyond_0 = true;

#line 607
            }

#line 607
            dy_3 = 0.0f;

#line 607
        }
        if(beyond_0)
        {

#line 608
            dx_2 = 9.9999998430674944e+17f;

#line 608
        }
        else
        {

#line 608
            dx_2 = min(sqrt(dx_2 * dx_2 + dy_3 * dy_3), 9.9999998430674944e+17f);

#line 608
        }

#line 608
        return dx_2;
    }
    float2 axis_4 = kernelContext_13->u_0->gradient_0.zw - kernelContext_13->u_0->gradient_0.xy;
    float len2_4 = dot(axis_4, axis_4);
    if(len2_4 <= 0.0f)
    {

#line 612
        dx_2 = 0.0f;

#line 612
    }
    else
    {

#line 612
        dx_2 = clamp(dot(local_2 - kernelContext_13->u_0->gradient_0.xy, axis_4) / len2_4, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 612
    }

#line 612
    return dx_2;
}


#line 623
float maskStopOpacity_0(int index_4, KernelContext_0 thread* kernelContext_14)
{
    int width_3 = int(kernelContext_14->u_0->colorB_0.x);
    int _S121 = index_4 % width_3;

#line 626
    int _S122 = int(kernelContext_14->u_0->colorB_0.y);

#line 626
    int _S123 = index_4 / width_3;

#line 626
    int3 _S124 = int3(_S121, _S122 + _S123, int(0));

#line 626
    return ((kernelContext_14->coverageTexture_0).read(vec<uint,2>(((_S124)).xy), uint(((_S124)).z)).x);
}


#line 617
float maskStopOffset_0(int index_5, KernelContext_0 thread* kernelContext_15)
{
    int width_4 = int(kernelContext_15->u_0->colorB_0.x);
    int _S125 = index_5 % width_4;

#line 620
    int _S126 = index_5 / width_4;

#line 620
    int3 _S127 = int3(_S125, _S126, int(0));

#line 620
    return ((kernelContext_15->coverageTexture_0).read(vec<uint,2>(((_S127)).xy), uint(((_S127)).z)).x);
}


#line 634
float maskOpacity_0(float t_2, KernelContext_0 thread* kernelContext_16)
{
    int count_1 = int(kernelContext_16->u_0->flags_0.w);
    if(t_2 != t_2)
    {

#line 637
        float _S128 = maskStopOpacity_0(count_1 - int(1), kernelContext_16);

#line 637
        return _S128;
    }

#line 637
    int low_1 = int(0);

#line 637
    int high_1 = count_1;


    for(;;)
    {

#line 640
        if(low_1 < high_1)
        {
        }
        else
        {

#line 640
            break;
        }
        int middle_1 = (low_1 + high_1) / int(2);

#line 642
        float _S129 = maskStopOffset_0(middle_1, kernelContext_16);
        if(_S129 <= t_2)
        {

#line 643
            low_1 = middle_1 + int(1);

#line 643
        }
        else
        {

#line 643
            high_1 = middle_1;

#line 643
        }

#line 640
    }

#line 645
    int at_1 = low_1 - int(1);
    if(at_1 < int(0))
    {

#line 646
        float _S130 = maskStopOpacity_0(int(0), kernelContext_16);

#line 646
        return _S130;
    }

#line 647
    int _S131 = count_1 - int(1);

#line 647
    if(at_1 == _S131)
    {

#line 647
        float _S132 = maskStopOpacity_0(_S131, kernelContext_16);

#line 647
        return _S132;
    }

#line 647
    float _S133 = maskStopOffset_0(at_1, kernelContext_16);

    int _S134 = at_1 + int(1);

#line 649
    float _S135 = maskStopOffset_0(_S134, kernelContext_16);

#line 649
    float _S136 = maskStopOpacity_0(at_1, kernelContext_16);

#line 649
    float _S137 = maskStopOpacity_0(_S134, kernelContext_16);


    return _S136 + (_S137 - _S136) * saturate((t_2 - _S133) / (_S135 - _S133));
}


#line 652
struct pixelOutput_7
{
    float4 output_8 [[color(0)]];
};


#line 663
[[fragment]] pixelOutput_7 opacity_mask_composite(float4 position_7 [[position]], DrawUniforms_0 constant* u_9 [[buffer(0)]], texture2d<float, access::sample> colorTexture_9 [[texture(1)]], texture2d<float, access::sample> coverageTexture_9 [[texture(0)]], sampler textureSampler_9 [[sampler(0)]])
{

#line 663
    thread KernelContext_0 kernelContext_17;

#line 663
    (&kernelContext_17)->u_0 = u_9;

#line 663
    (&kernelContext_17)->colorTexture_0 = colorTexture_9;

#line 663
    (&kernelContext_17)->coverageTexture_0 = coverageTexture_9;

#line 663
    (&kernelContext_17)->textureSampler_0 = textureSampler_9;

    float2 pixel_5 = position_7.xy;

    float _S138 = pixel_5.x;

#line 667
    float _S139 = pixel_5.y;

#line 666
    float2 local_3 = float2(_S138 * u_9->inv0_0.x + _S139 * u_9->inv0_0.y + u_9->inv0_0.z, _S138 * u_9->inv1_0.x + _S139 * u_9->inv1_0.y + u_9->inv1_0.z);

#line 672
    float edge_0 = clamp(0.5f - sdRoundedRect_0(local_3 - u_9->rect_0.xy, u_9->rect_0.zw, float4(0.0f, 0.0f, 0.0f, 0.0f)) * u_9->inv0_0.w, 0.0f, 1.0f);
    if(edge_0 <= 0.0f)
    {

#line 673
        discard_fragment();

#line 673
    }

    int3 _S140 = int3(int2(pixel_5), int(0));

#line 675
    float4 texel_3 = (((&kernelContext_17)->colorTexture_0).read(vec<uint,2>(((_S140)).xy), uint(((_S140)).z)));
    if((texel_3.w) <= 0.0f)
    {

#line 676
        discard_fragment();

#line 676
    }

    float _S141 = (&kernelContext_17)->u_0->colorA_0.w * edge_0;

#line 678
    float _S142 = maskParameter_0(local_3, &kernelContext_17);

#line 678
    float _S143 = maskOpacity_0(_S142, &kernelContext_17);

#line 678
    float alpha_2 = _S141 * _S143;

#line 678
    float alpha_3;
    if(((&kernelContext_17)->u_0->flags_0.z) > 0.5f)
    {

#line 679
        alpha_3 = alpha_2 * clamp(0.5f - sdRoundedRect_0(pixel_5 - (&kernelContext_17)->u_0->clipRect_0.xy, (&kernelContext_17)->u_0->clipRect_0.zw, (&kernelContext_17)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 679
    }
    else
    {

#line 679
        alpha_3 = alpha_2;

#line 679
    }

#line 686
    if(!(alpha_3 > 0.0f))
    {

#line 686
        discard_fragment();

#line 686
    }

#line 686
    pixelOutput_7 _S144 = { texel_3 * float4(min(alpha_3, 1.0f))  };

    return _S144;
}

