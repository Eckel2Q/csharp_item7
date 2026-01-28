# Project Title: BusStopWebJob
A .Net web console to source Bus Stop data from source Bus Stop data from the [National Public Transport Access Nodes (NaPTAN) and National Public Transport Gazetteer (NPTG) API](https://naptan.api.dft.gov.uk/) and store it to file.

## Overview
The app sources Stop Points (Bus Stops) by ATCO code and saves it as JSON in the format of to a local file: 
```json
[
  {
    "naptanId": "490014442S",
    "atcoAreaCode": "490",
    "commonName": "Westerham Heights",
    "indicator": "->S",
    "status": "active",
    "type": "BCT",
    "position": {
      "lat": 51.292912,
      "lng": 0.05559
    }
  },
  {
    "naptanId": "490014442N",
    "atcoAreaCode": "490",
    "commonName": "Westerham Heights",
    "indicator": "->N",
    "status": "active",
    "type": "BCT",
    "position": {
      "lat": 51.29324,
      "lng": 0.055199999
    }
  },
  ...
]
```

## Getting Started
To run the app, unzip the files then from Visual Studio 2022 add an existing project and select the file {BusStopWebJob.csproj}. The project is a .Net 9 app.

## Dependencies
The retrieved data is saved to a JSON file held in the user's download folder.

## Future Work
* This app is destined to be run as a WebJob on Azure:
** with the sourced data to be saved to an Azure Storage blob object (rather  than a local file),
** and the file's contents will be read into a SqlServer database.
* Additional error handling for missing configuration values.